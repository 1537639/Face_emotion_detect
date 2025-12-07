using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
 
public class Paint : MonoBehaviour
{
    [Header("画板")]
    public RawImage rawImage;
    [Header("所画的图片")]
    public Texture2D texture;
    [Header("画笔颜色")]
    public Color paintColor = Color.black;
    [Header("画笔大小")]
    public float brushSize = 10;
    
    private Vector2? lastMousePos = null; //上一次的鼠标位置
    private bool isDrawing = false; //是否正在绘制
 
    void Start()
    {
        RectTransform rt = rawImage.rectTransform;
        int width = (int)rt.rect.width;
        int height = (int)rt.rect.height;
    
        texture = new Texture2D(width, height);
        rawImage.texture = texture;
        ClearTexture();
    }
 
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            paintColor = Color.white;
        }
        
        if (Input.GetMouseButtonDown(0))
        {
            lastMousePos = null;
            isDrawing = true;
        }
 
        if (Input.GetMouseButton(0))
        {
            Vector2 pixelUV = GetPixelUV();
            if (isDrawing && lastMousePos.HasValue && lastMousePos.Value != pixelUV)
            {
                DrawLine(lastMousePos.Value, pixelUV);
            }
            lastMousePos = pixelUV;
        }
        else
        {
            isDrawing = false;
            lastMousePos = null;
        }
    }
 
    Vector2 GetPixelUV()
    {
        Vector2 mousePos = Input.mousePosition;
        RectTransform rt = rawImage.rectTransform;
        Vector2 localMousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mousePos, null, out localMousePos);
        localMousePos += new Vector2(rt.rect.width / 2, rt.rect.height / 2);
        Vector2 pixelUV = new Vector2(localMousePos.x * texture.width / rt.rect.width, localMousePos.y * texture.height / rt.rect.height);
        return pixelUV;
    }
 
    void DrawLine(Vector2 start, Vector2 end)
    {
        float distance = Vector2.Distance(start, end);
        int steps = Mathf.CeilToInt(distance * Mathf.Max(2, 10 / brushSize)); // 根据笔刷大
        // int steps = (int)Vector2.Distance(start, end);
        for (int i = 0; i <= steps; i++)
        {
            Vector2 point = Vector2.Lerp(start, end, i / (float)steps);
            Draw(point);
        }
        texture.Apply();
    }
 
    void Draw(Vector2 pixelUV)
    {
        float radius = brushSize / 2f;
        float rSquared = radius * radius;

        // 围绕圆心遍历一个正方形区域
        for (int x = -(int)radius; x <= (int)radius; x++)
        {
            for (int y = -(int)radius; y <= (int)radius; y++)
            {
                // 当前像素坐标（围绕中心偏移）
                int texX = (int)pixelUV.x + x;
                int texY = (int)pixelUV.y + y;

                // 判断是否在圆内
                if (x * x + y * y <= rSquared)
                {
                    // 边界检查
                    if (texX >= 0 && texX < texture.width &&
                        texY >= 0 && texY < texture.height)
                    {
                        texture.SetPixel(texX, texY, paintColor);
                    }
                }
            }
    }
    }
 
    void ClearTexture()
    {
        for (int x = 0; x < texture.width; x++)
        {
            for (int y = 0; y < texture.height; y++)
            {
                texture.SetPixel(x, y, Color.white);
            }
        }
        texture.Apply();
    }
}