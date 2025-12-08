using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

// 继承IPointerEnterHandler和IPointerExitHandler来监听鼠标悬停事件
public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Image buttonImage;
    private Dictionary<string, string> hoverMap;

    void Awake()
    {
        buttonImage = GetComponent<Image>();
        hoverMap = new Dictionary<string, string>()
        {
            { "home_button", "home_button_1" },
            { "game_button", "game_button_1" },
            { "store_button", "store_button_1" },
            { "diary_button", "diary_button_1" },            
            { "feed_button", "feed_button_1" },
        };
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        string currentName = buttonImage.sprite.name;
        Debug.Log(currentName);
        string hoverName = hoverMap[currentName];
        Debug.Log(hoverName);
            // 尝试加载悬停图片
        Sprite hoverSprite = Resources.Load<Sprite>(hoverName);
        buttonImage.sprite = hoverSprite;

    }

    public void OnPointerExit(PointerEventData eventData)
    {
        string currentName = buttonImage.sprite.name;
        foreach (var pair in hoverMap)
        {
            if (pair.Value == currentName) // 找到了悬停图片对应的正常图片名称
            {
                string normalName = pair.Key;
                // 尝试加载正常图片
                Sprite normalSprite = Resources.Load<Sprite>(normalName);
                buttonImage.sprite = normalSprite;
            }
        }
    }
}