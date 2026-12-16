using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ShiftList : MonoBehaviour
{
    public RectTransform[] cards;
    public RectTransform pointer;
    public CanvasGroup[] shades;
    public GameObject[] locks;
    public TMP_Text[] notes;
    public TMP_Text action;
    public CanvasGroup glow;
    int selected;
    int open;
    bool centered;
    float scroll;
    public int Level => selected + 1;

    public void Show()
    {
        open = ShiftBook.Open;
        selected = open - 1;
        scroll = selected;
        centered = false;
        gameObject.SetActive(true);
        for (int i = 0; i < cards.Length; i++)
        {
            locks[i].SetActive(i >= open);
            int seconds = ShiftBook.TimeFor(i + 1);
            notes[i].text = (seconds / 60) + ":" + (seconds % 60).ToString("00") + "   /   " + ShiftBook.Count(i + 1);
        }
        Paint();
    }

    public int Read(InputMode.Hand hand, BoardUI ui)
    {
        if (!hand.tracked)
        {
            centered = false;
            return 0;
        }
        if (hand.secondaryDown)
            return -1;
        float axis = hand.axis.y;
        if (Mathf.Abs(hand.axis.x) > Mathf.Abs(axis))
            axis = -hand.axis.x;
        if (Mathf.Abs(axis) < .28f)
            centered = true;
        if (centered && Mathf.Abs(axis) > .62f)
        {
            centered = false;
            selected = Mathf.Clamp(selected + (axis < 0 ? 1 : -1), 0, cards.Length - 1);
            ui.Sound("hover");
        }
        glow.alpha = hand.stickTouch ? 1f : .55f;
        if (hand.stickDown && selected < open)
            return Level;
        if (hand.stickDown)
            ui.Sound("turn");
        return 0;
    }

    void Update()
    {
        scroll = Mathf.MoveTowards(scroll, selected, Time.unscaledDeltaTime * 7);
        Paint();
    }

    void Paint()
    {
        float center = Mathf.Clamp(scroll, 1.65f, cards.Length - 2.65f);
        pointer.anchoredPosition = new Vector2(0, -(scroll - center) * 39);
        for (int i = 0; i < cards.Length; i++)
        {
            float y = i - center;
            float distance = Mathf.Abs(y);
            cards[i].gameObject.SetActive(distance < 2.40f);
            cards[i].anchoredPosition3D = new Vector3(Mathf.Abs(i - scroll) * 5, -y * 39, -5 * Mathf.Max(0, 1 - Mathf.Abs(i - scroll)));
            shades[i].alpha = Mathf.Clamp01((2.40f - distance) * 2.5f) * (i >= open ? .40f : 1f) * (1f - .23f * Mathf.Clamp01(Mathf.Abs(i - scroll)));
        }
        action.text = selected < open ? "R   Выбрать" : "Закрыто";
    }
}
