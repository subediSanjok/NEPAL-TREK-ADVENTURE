namespace NepalTrek.Trekking
{
    /// <summary>
    /// Common contract for world interactions (teahouses, water springs, signposts, camp tents, NPCs, motorcycles).
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact(TrekVitalsSystem vitals, BackpackInventory inventory);
    }
}
