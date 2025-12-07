using UnityEngine;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.Collections;
using System;
using UnityEngine.UI;

public class CameraReceiver : MonoBehaviour
{
    private TcpClient client;
    private bool isReceiving = false;
    private Thread receiveThread;
    NetworkStream stream;

    private TcpClient image_client;
    private Thread receiveImagethread;
    NetworkStream image_stream;
    Texture2D tex;
    public GameObject rawimage;
    RawImage ri;
    private byte[] currentImage;

    public EmotionData currentData = new EmotionData();

    [System.Serializable]
    public class EmotionData
    {
        public int emotion_label;  // 1-5 情绪标签 (1-6) 1高兴、2不高兴、3惊讶、4中性、5未知
        public int emotion_level;  // 0-4 情绪等级 (0-4)
        public bool detect_face;
    }
    
    private void Start()
    {
        tex = new Texture2D(2, 2);
        ri = rawimage.GetComponent<RawImage>();
        ri.texture = tex;
        try
        {
            client = new TcpClient("127.0.0.1", 5000);
            stream = client.GetStream();

            image_client = new TcpClient("127.0.0.1", 5001);
            image_stream = image_client.GetStream();

            isReceiving = true;
            Debug.Log("连接成功");

            receiveThread = new Thread(new ThreadStart(ReceiveData));
            receiveThread.Start();
            receiveImagethread =new Thread(new ThreadStart(ReceiveImagedata));
            receiveImagethread.Start();
        }
        catch (Exception e)
        {
            Debug.LogError($"连接失败: {e.Message}");
        }
    }

    private void Update()
    {
        tex.LoadImage(currentImage);
        ri.texture = tex;
        ri.material.mainTexture = tex;
    }

    private void ReceiveImagedata()
    {
        image_stream = image_client.GetStream();
        byte[] lengthBuffer = new byte[4];
        
        while (isReceiving && image_client.Connected)
        {
            try
            {
                // 读取4字节的数据长度
                int bytesRead = image_stream.Read(lengthBuffer, 0, 4);
                if (bytesRead != 4) break;
                if (BitConverter.IsLittleEndian)
                Array.Reverse(lengthBuffer);
                

                int dataLength = System.BitConverter.ToInt32(lengthBuffer, 0);

                // 读取图像数据
                byte[] imageBuffer = new byte[dataLength];
                int totalRead = 0;
                
                while (totalRead < dataLength)
                {
                    bytesRead = image_stream.Read(imageBuffer, totalRead, dataLength - totalRead);
                    if (bytesRead == 0) break;
                    totalRead += bytesRead;
                }

                currentImage = imageBuffer;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"接收错误: {e.Message}");
                break;
            }
        }
    }
    
    private void ReceiveData()
    {
        stream = client.GetStream();
        byte[] lengthBuffer = new byte[4];
        
        while (isReceiving && client.Connected)
        {
            try
            {
                // 读取4字节的数据长度
                int bytesRead = stream.Read(lengthBuffer, 0, 4);
                if (bytesRead != 4) break;
                
                int dataLength = System.BitConverter.ToInt32(lengthBuffer, 0);
                
                // 读取JSON数据
                byte[] jsonBuffer = new byte[dataLength];
                int totalRead = 0;
                
                while (totalRead < dataLength)
                {
                    bytesRead = stream.Read(jsonBuffer, totalRead, dataLength - totalRead);
                    if (bytesRead == 0) break;
                    totalRead += bytesRead;
                }
                
                // 解析JSON
                string jsonStr = Encoding.UTF8.GetString(jsonBuffer);
                EmotionData newData = JsonUtility.FromJson<EmotionData>(jsonStr);
                
                // 存储数据
                lock (this)
                {
                    currentData = newData;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"接收错误: {e.Message}");
                break;
            }
        }
    }

    private void OnDestroy()
    {
        isReceiving = false;
        client?.Close();
        image_client?.Close();
    }

    
}

