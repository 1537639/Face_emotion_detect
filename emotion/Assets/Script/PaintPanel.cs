using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
 
public class PaintPanel : MonoBehaviour
{
    public Paint paint;
    public Button[] colorButtons;
    public Slider sizeSlider;
    
    private void Awake()
    {
        foreach (var colorButton in colorButtons)
        {
            colorButton.onClick.AddListener(() =>
            {
                paint.paintColor = colorButton.GetComponent<Image>().color;
            });
        }
        
        sizeSlider.onValueChanged.AddListener((value) =>
        {
            paint.brushSize = value;
        });
    }
}