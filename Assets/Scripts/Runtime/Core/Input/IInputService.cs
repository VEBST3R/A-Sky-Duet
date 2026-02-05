namespace SkyDuet.Core.Input
{
    public interface IInputService
    {
        // True only on the frame the press begins (tap / mouse down / touch began)
        bool IsPressedThisFrame { get; }
        // True while input is being held (mouse held / touch stationary or moved)
        bool IsHeld { get; }
        void Tick();
    }
}
