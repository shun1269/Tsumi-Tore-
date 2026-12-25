/// <summary>
/// 1フレーム分の操作。Pressed は押された瞬間、Held は押しっぱなしを表す。
/// </summary>
public struct PlayInput
{
    public bool LeftPressed;
    public bool LeftHeld;
    public bool RightPressed;
    public bool RightHeld;
    public bool SoftDropPressed;
    public bool SoftDropHeld;
    public bool HardDropPressed;
    public bool RotateClockwisePressed;
    public bool RotateCounterClockwisePressed;
    public bool HoldPressed;
}
