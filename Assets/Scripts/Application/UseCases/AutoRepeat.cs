/// <summary>
/// 左右キーの長押し移動（DAS / ARR）を計算する。
/// </summary>
public class AutoRepeat
{
    private int _direction; // -1: 左, 0: なし, 1: 右
    private float _timer;

    public void Reset()
    {
        _direction = 0;
        _timer = 0f;
    }

    /// <summary>
    /// このフレームで横に動かすマス数を返す（負なら左、正なら右）。
    /// 左右が同時に押されているときは、後から押した方を優先する。
    /// </summary>
    public int Update(PlayInput input, float deltaTime, float delay, float interval)
    {
        if (input.LeftPressed || input.RightPressed)
        {
            _direction = input.RightPressed ? 1 : -1;
            _timer = 0f;
            return _direction;
        }

        bool isHeld = _direction < 0 ? input.LeftHeld : _direction > 0 && input.RightHeld;
        if (!isHeld)
        {
            // 反対側がまだ押されていれば、そちらの長押しとして数え直す
            _direction = input.LeftHeld ? -1 : input.RightHeld ? 1 : 0;
            _timer = 0f;
            return 0;
        }

        _timer += deltaTime;
        if (_timer < delay)
        {
            return 0;
        }

        // ARRが0以下なら、壁まで一瞬で動かす
        if (interval <= 0f)
        {
            return _direction * Field.WIDTH;
        }

        int steps = 0;
        while (_timer >= delay && steps < Field.WIDTH)
        {
            _timer -= interval;
            steps++;
        }

        return _direction * steps;
    }
}
