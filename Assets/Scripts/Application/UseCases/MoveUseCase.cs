using UnityEngine;
using VContainer;

public class MoveUseCase
{
    private readonly Field _field;

    [Inject]
    public MoveUseCase(Field field)
    {
        _field = field;
    }

    /// <summary>
    ///  ミノを指定した方向に移動させる。移動が成功した場合はtrueを返し、失敗した場合はfalseを返す。
    /// メソッド内部では、trueの場合にミノの移動処理が行われ、Positionが更新される。
    /// </summary>
    /// <param name="mino"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    public bool TryMove(Tetrimino mino, Vector2Int direction)
    {
        Vector2Int newPosition = mino.Position + direction;
        
        if(_field.CanPlace(mino, newPosition, mino.Rotation))
        {
            mino.Position = newPosition;
            return true;
        }
        return false;
    }
}
