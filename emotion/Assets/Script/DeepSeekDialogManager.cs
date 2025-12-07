using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
public class DeepSeekDialogManager : MonoBehaviour
{
    // DeepSeek API配置
    private const string API_URL = "https://api.deepseek.com/v1/chat/completions";
    [SerializeField] private string apiKey = "";
    [SerializeField] private string model = "deepseek-chat";
    [TextArea(3, 10)]
    [SerializeField] private string systemPrompt = "";
    private CameraReceiver receiver;
    public Responsejson responsejson;

    //记录提醒次数
    private bool face_notice = false;
    private bool Unknow_notice = false;
    
    // 对话历史
    [SerializeField] private List<ChatMessage> messageHistory = new List<ChatMessage>();

    // 消息结构
    [Serializable]
    private class ChatMessage
    {
        public string role;
        public string content;
        public ChatMessage(string role, string content)
        {
            this.role = role;
            this.content = content;
        }
    }

    // API请求结构
    [Serializable]
    private class ApiRequest
    {
        public string model;
        public List<ChatMessage> messages;
        public float temperature = 0.7f;
        public class reason_format
        {
            public string type = "json_object";
        }
        public ApiRequest(string model, List<ChatMessage> messages)
        {
            this.model = model;
            this.messages = messages;
        }
    }
    
    // API响应结构
    [Serializable]
    private class ApiResponse
    {
        public List<Choice> choices;
        [Serializable]
        public class Choice
        {
            public Message message;
            [Serializable]
            public class Message
            {
                public string role;
                public string content;
            }
        }
    }

    [Serializable]
    public class Responsejson
    {
        public string response;
        public bool confidence;
        public string lan_emotion;
    }

    void Awake()
    {
        InitializeWithSystemPrompt();
        // 获取场景里 CameraReceiver 组件
        receiver = FindObjectOfType<CameraReceiver>();
    }

    private void InitializeWithSystemPrompt()
    {
        messageHistory.Clear();
        if (!string.IsNullOrEmpty(systemPrompt))
        {
            messageHistory.Add(new ChatMessage("system", systemPrompt));
            Debug.Log("已设置AI角色：" + systemPrompt);
        }
    }

    // 发送消息到DeepSeek并获取响应
    public IEnumerator SendMessageToAI(string userMessage, Action<string>onResponse, Action<string> onError)
    {

        //添加用户信息到历史
        string labelText = receiver.currentData.emotion_label switch
        {
            1 => "高兴",
            2 => "不高兴",
            3 => "惊讶",
            4 => "中性",
            5 => "未知",
            _ => "未知"
        };
        string result = $"  当前面部识别系统提示： emotion_label = {labelText}， emotion_level = {receiver.currentData.emotion_level}, ";
        if(receiver.currentData.emotion_label == 5 && !Unknow_notice)
        {
            result = result + $"系统建议：目前长期无法判断用户的情绪，无法看见用户的脸部，大提醒一次，用温柔易懂的语气询问孩子是否刚刚离开了摄像头范围，或光线太暗，或光线没有正对面部，脸部没有摆正等";
            Unknow_notice = true;
        }
        else if(receiver.currentData.emotion_label != 5)
        {
            Unknow_notice =false;
        }

        if(!receiver.currentData.detect_face && !face_notice && !Unknow_notice)
        {
            result = result + $"系统建议：目前无法检测到用户的脸部，可能是光线太暗，光线没有正对脸部照明，脸部没有摆正，用户短暂离开了摄像头范围导致，请提醒用户";
            face_notice = true;
        }
        else if(receiver.currentData.detect_face)
        {
            face_notice = false;
        }
        userMessage = "用户消息：" + userMessage + "\n\n" + result;
        messageHistory.Add(new ChatMessage("user", userMessage));
        

        // 构建API请求
        ApiRequest request = new ApiRequest(model, messageHistory);
        string json = JsonUtility.ToJson(request);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
        // 创建网络请求
        using (UnityWebRequest www = UnityWebRequest.Post(API_URL, ""))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + apiKey);
            // 发送请求
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                // 解析响应
                ApiResponse response = JsonUtility.FromJson<ApiResponse>(www.downloadHandler.text);
                if (response != null && response.choices.Count > 0)
                {
                    responsejson = JsonUtility.FromJson<Responsejson>(response.choices[0].message.content);
                    string aiMessage = responsejson.response;
                    messageHistory.Add(new ChatMessage("assistant", response.choices[0].message.content));
                    onResponse?.Invoke(aiMessage);
                }
                else
                {       
                 onError?.Invoke("响应解析失败：" + www.downloadHandler.text);
                }
            }
            else
            {
                onError?.Invoke("网络错误：" + www.error);
            }
        }
    }  
    
    // 清空对话历史
    public void ClearHistory()
    {
        messageHistory.Clear();
    }
}
