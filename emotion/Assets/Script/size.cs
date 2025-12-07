using UnityEngine.UI;
using UnityEngine;

public class size : MonoBehaviour
{
    public Slider slider;
    public Transform target;
    private const float a = 0.125f;

    void Start()
    {
        UpdateScale(slider.value);
        slider.onValueChanged.AddListener( value => {
            UpdateScale(value);
        });
    }

    void UpdateScale(float v)
    {
        float s = a * v;  
        target.localScale = new Vector3(s, s, s);
    }
}
