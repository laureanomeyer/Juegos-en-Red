
public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract(Interactor who);
    void Interact(Interactor who);
}