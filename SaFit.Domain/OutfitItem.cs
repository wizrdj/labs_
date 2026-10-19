namespace SaFit.Domain;
  
// Промежуточная таблица M2M: Outfit ↔ WardrobeItem.
// Важно: НЕ наследует BaseEntity и не имеет своего Id — ключ будет СОСТАВНЫМ (OutfitId + WardrobeItemId), настроим в конфиге.
public class OutfitItem
{
    // сторона 1 — образ
    public Guid OutfitId { get; private set; }
    public Outfit? Outfit { get; private set; }
  
// сторона 2 — вещь (по аналогии со стороной 1, но для WardrobeItem)
// ...две строки сам...
    public Guid WardrobeItemId { get; private set; }
    public WardrobeItem? WardrobeItem { get; private set; }
    
  
// полезная нагрузка M2M
    public int Position { get; private set; }
  
// EF материализует через этот конструктор (как в User/WardrobeItem — параметры по именам полей)
    public OutfitItem(Guid outfitId, Guid wardrobeItemId, int position)
    {
        OutfitId = outfitId;
        WardrobeItemId = wardrobeItemId;
        Position = position;
    }

}