using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// タイトル・パワーアップ選択・ポーズ・リザルト等のすべてのUIボタンを
/// Proコントローラーの「左スティック / L・Rボタンで選択・Aボタンで決定」できるようにするスクリプト
/// </summary>
public class ControllerUINavigator : MonoBehaviour
{
    [Header("スティック操作設定")]
    public float stickThreshold = 0.5f;   // カーソル移動とみなすスティックの傾き
    public float repeatDelay = 0.22f;     // スティックを倒し続けた時の連続移動間隔（秒）

    private float nextMoveTime = 0f;
    private GameObject lastSelected;

    void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        // 1. 現在アクティブ（表示中）なボタン一覧を取得
        List<Button> activeButtons = GetActiveButtons();
        if (activeButtons.Count == 0)
        {
            lastSelected = null;
            return;
        }

        // 2. 何も選択されていない、または非表示のボタンが選択されたままなら最初のボタンを自動選択
        GameObject current = es.currentSelectedGameObject;
        if (current == null || !current.activeInHierarchy || current.GetComponent<Button>() == null)
        {
            es.SetSelectedGameObject(activeButtons[0].gameObject);
            current = activeButtons[0].gameObject;
        }

        // 選択ボタンが変わったら見た目を強調
        if (current != lastSelected)
        {
            UpdateButtonHighlight(activeButtons, current);
            lastSelected = current;
        }

        Gamepad pad = Gamepad.current;
        if (pad == null) return;

        // 3. 左スティック または L・Rボタン（ZL・ZR含む）で選択ボタンを移動
        int dir = 0;

        if (pad.leftShoulder.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame)
        {
            dir = -1;
        }
        else if (pad.rightShoulder.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame)
        {
            dir = 1;
        }
        else
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.magnitude > stickThreshold && Time.unscaledTime >= nextMoveTime)
            {
                if (Mathf.Abs(stick.x) >= Mathf.Abs(stick.y))
                {
                    dir = stick.x > 0 ? 1 : -1;
                }
                else
                {
                    dir = stick.y < 0 ? 1 : -1;
                }
                nextMoveTime = Time.unscaledTime + repeatDelay;
            }
            else if (stick.magnitude <= stickThreshold)
            {
                nextMoveTime = 0f;
            }
        }

        if (dir != 0)
        {
            int currentIndex = activeButtons.FindIndex(b => b.gameObject == current);
            if (currentIndex >= 0)
            {
                int nextIndex = (currentIndex + dir + activeButtons.Count) % activeButtons.Count;
                es.SetSelectedGameObject(activeButtons[nextIndex].gameObject);
                SoundManager.Instance?.PlayClick();
            }
        }

        // 4. ProコンのAボタン（buttonEast / buttonSouth）で決定
        if (pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame)
        {
            Button btn = current.GetComponent<Button>();
            if (btn != null && btn.interactable)
            {
                btn.onClick.Invoke();
            }
        }
    }

    private List<Button> GetActiveButtons()
    {
        Button[] allButtons = GetComponentsInChildren<Button>(false);
        List<Button> list = new List<Button>();
        for (int i = 0; allButtons.Length > i; i++)
        {
            if (allButtons[i].gameObject.activeInHierarchy && allButtons[i].interactable)
            {
                list.Add(allButtons[i]);
            }
        }
        return list;
    }

    private void UpdateButtonHighlight(List<Button> buttons, GameObject selectedObj)
    {
        for (int i = 0; buttons.Count > i; i++)
        {
            if (buttons[i].gameObject == selectedObj)
            {
                buttons[i].transform.localScale = new Vector3(1.12f, 1.12f, 1f);
            }
            else
            {
                buttons[i].transform.localScale = Vector3.one;
            }
        }
    }
}
