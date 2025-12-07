using UnityEngine;
using UnityEngine.UI;

public class DialogUIController : MonoBehaviour
{
    [SerializeField] private DeepSeekDialogManager dialogManager;
    [SerializeField] private InputField userInputField;
    [SerializeField] private Text aiResponseText;
    [SerializeField] private Button sendButton;
    
    void Start()
    {
        sendButton.onClick.AddListener(SendUserMessage);
        userInputField.onEndEdit.AddListener(HandleEndEdit);
        StartCoroutine(dialogManager.SendMessageToAI("你好啊",(response) => { aiResponseText.text = response; },(error) => { aiResponseText.text = "错误：" + error; }));
    }

    private void SendUserMessage()
    {
        string userMessage = userInputField.text.Trim();
        if (string.IsNullOrEmpty(userMessage)) return;
        
        // 显示加载状态
        aiResponseText.text = "嗯...";
        // 发送消息到AI
        StartCoroutine(dialogManager.SendMessageToAI(userMessage,(response) => { aiResponseText.text = response; },(error) => { aiResponseText.text = "错误：" + error; }));
        // 清空输入框
        userInputField.text = "";
    }
    
    private void HandleEndEdit(string inputText)
    {
        if (string.IsNullOrWhiteSpace(inputText)) return;
        SendUserMessage();
    }
}