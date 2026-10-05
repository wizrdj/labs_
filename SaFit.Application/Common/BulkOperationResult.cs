namespace SaFit.Application.Common;

// Результат по ОДНОМУ элементу bulk-операции.
public class BulkItemResult
{
    public int Index { get; set; }        // порядковый номер элемента во входном списке
    public bool Success { get; set; }
    public Guid? Id { get; set; }         // заполнен при успешном создании
    public string? Error { get; set; }    // заполнен при ошибке
}

// Сводный результат всей bulk-операции.
public class BulkOperationResult
{
    public int TotalProcessed { get; set; }
    public int SucceededCount { get; set; }
    public int FailedCount { get; set; }
    public List<BulkItemResult> Results { get; set; } = new();
}