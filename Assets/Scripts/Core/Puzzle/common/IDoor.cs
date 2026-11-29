// GAME LOOP. Contrato de cualquier puerta (o mecanismo) que un puzzle pueda abrir y cerrar.
// Hay una implementación que sube la puerta (SlidingDoor); se pueden hacer otras
// (con Animator, que baje, que se deslice de costado) sin tocar los puzzles.
public interface IDoor
{
    bool IsOpen { get; }
    void SetOpen(bool open);
}
