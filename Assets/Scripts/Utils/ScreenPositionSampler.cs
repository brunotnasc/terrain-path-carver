using UnityEngine;

public class ScreenPositionSampler : PositionSampler
{
    protected override void Initialize()
    {
        if (!cam.orthographic)
            Debug.LogWarning("Perspective Camera! The WorldPositionSampler is designed to work with an orthographic projection camera.");
    }

    protected override Vector3 SamplePositionAt(Vector2 screenSpacePosition)
    {
        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h) /// Out of screen bounds
            throw new System.Exception("Mouse cursor out of screen bounds!");

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;

        return new Vector3(x, y, 0f);
    }
}
