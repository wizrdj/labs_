using System.Text.Json;
using SaFit.Domain;

namespace SaFit.Infrastructure;

// abstract: напрямую не создаётся, только конкретные наследники (WardrobeItemRepository).
// where T : BaseEntity — то самое обещание, что у T есть Id/CreatedAt/UpdatedAt.
public abstract class FileStorageRepository<T> where T : BaseEntity
{
    // Путь к json-файлу ЭТОЙ сущности (напр. "data/wardrobeitems.json").
    // Приходит снаружи — от наследника. readonly: задаётся в конструкторе и не меняется.
    private readonly string _filePath;

    // "Замок" для потокобезопасности: внутрь чтения/записи пускаем по одному потоку.
    // (1, 1) = сейчас свободен один слот, максимум один. Разберём ниже, когда будем им пользоваться.
    private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

    // Настройки сериализации. WriteIndented — чтобы json в файле был читаемым, с отступами.
    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { WriteIndented = true };

    // Конструктор protected: вызвать можно только из наследника (через base(...)), не снаружи.
    protected FileStorageRepository(string filePath)
    {
        _filePath = filePath;
    }
    
    
    // Прочитать весь список из файла. Без замка — его держит вызывающий CRUD-метод.
    private async Task<List<T>> ReadAllAsync()
    {
        if (!File.Exists(_filePath))
            return new List<T>();   // файла ещё нет — это не ошибка, просто пусто

        var json = await File.ReadAllTextAsync(_filePath);
        
        return JsonSerializer.Deserialize<List<T>>(json, _jsonOptions) ?? new List<T>();
    }

    // Записать весь список в файл АТОМАРНО: во временный файл, затем переименовать.
    private async Task WriteAllAsync(List<T> items)
    {
        var json = JsonSerializer.Serialize(items, _jsonOptions);
        var tempPath = _filePath + ".tmp";

        // гарантируем, что папка под файл существует
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        await File.WriteAllTextAsync(tempPath, json);
        
        File.Move(tempPath, _filePath, overwrite: true);
    }
    
    public async Task<IEnumerable<T>> GetAllAsync()
    {
        await _semaphore.WaitAsync();
        try
        {
            return await ReadAllAsync();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // Добавить новый элемент.
    public async Task<T> CreateAsync(T item)
    {
        await _semaphore.WaitAsync();
        try
        {
            var items = await ReadAllAsync();   // прочитать
            items.Add(item);                    // изменить
            await WriteAllAsync(items);         // записать обратно — всё под одним замком
            return item;
        }
        finally
        {
            _semaphore.Release();
        }
    }
    
    public async Task<T?> GetByIdAsync(Guid id)
    {
        await _semaphore.WaitAsync();
        try
        {
            var items = await ReadAllAsync();
            return items.FirstOrDefault(x => x.Id == id);
        }
        
        finally
        {
            _semaphore.Release();
        }
    }

    // Обновить существующий. Если такого Id нет — бросить исключение (контракт обещает не-null).
    public async Task<T> UpdateAsync(T item)
    {
        await _semaphore.WaitAsync();
        try
        {
            var items = await ReadAllAsync();
            var index = items.FindIndex(x => x.Id == item.Id);
            if (index == -1)
                throw new KeyNotFoundException();
            else items[index] = item;
            await WriteAllAsync(items);
            return item;
        }
        finally
        {
            _semaphore.Release();
        }
    }
  
    // Удалить по Id. Если такого нет — просто ничего не произойдёт, это не ошибка.
    public async Task DeleteAsync(Guid id)
    {
        await _semaphore.WaitAsync(); 
        try
        {
            var items = await ReadAllAsync();
            items.RemoveAll(x => x.Id == id);
            await WriteAllAsync(items);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // Найти все элементы, подходящие под условие. База для специфичных поисков наследников.
    public async Task<IEnumerable<T>> FindAsync(Func<T, bool> predicate)
    {
        await _semaphore.WaitAsync();
        try
        {
            var items = await ReadAllAsync();
            return items.Where(predicate).ToList();
        }
        finally
        {
            _semaphore.Release();
        }
    }
  
    

}