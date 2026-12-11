using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class UI_Base : MonoBehaviour
{
    readonly Dictionary<Type, Object[]> _objects = new Dictionary<Type, Object[]>();
    bool _init = false;

    void Awake()
    {
        Init();
    }

    public virtual bool Init()
    {
        if (_init)
            return false;

        _init = true;
        return true;
    }

    protected void Bind<T>(Type enumType) where T : Object
    {
        string[] names = Enum.GetNames(enumType);
        Object[] objects = new Object[names.Length];
        _objects[typeof(T)] = objects;

        for (int i = 0; i < names.Length; i++)
        {
            if (typeof(T) == typeof(GameObject))
                objects[i] = Utils.FindChild(gameObject, names[i], true, true);
            else
                objects[i] = Utils.FindChild<T>(gameObject, names[i], true, true);

            if (objects[i] == null)
                Debug.LogWarning($"[UI_Base] Failed to bind '{names[i]}' ({typeof(T).Name}) on {name}");
        }
    }

    protected void BindObject(Type enumType) { Bind<GameObject>(enumType); }
    protected void BindText(Type enumType) { Bind<TMP_Text>(enumType); }
    protected void BindButton(Type enumType) { Bind<Button>(enumType); }
    protected void BindImage(Type enumType) { Bind<Image>(enumType); }
    protected void BindSlider(Type enumType) { Bind<Slider>(enumType); }

    protected T Get<T>(int idx) where T : Object
    {
        if (_objects.TryGetValue(typeof(T), out Object[] objects) == false)
            return null;

        if (idx < 0 || idx >= objects.Length)
            return null;

        return objects[idx] as T;
    }

    protected GameObject GetObject(int idx) { return Get<GameObject>(idx); }
    protected TMP_Text GetText(int idx) { return Get<TMP_Text>(idx); }
    protected Button GetButton(int idx) { return Get<Button>(idx); }
    protected Image GetImage(int idx) { return Get<Image>(idx); }
    protected Slider GetSlider(int idx) { return Get<Slider>(idx); }

    public static void BindEvent(GameObject go, Action<PointerEventData> action, Define.UIEvent type = Define.UIEvent.Click)
    {
        if (go == null || action == null)
            return;

        UI_EventHandler evt = Utils.GetOrAddComponent<UI_EventHandler>(go);

        switch (type)
        {
            case Define.UIEvent.Click:
                evt.OnClickHandler -= action;
                evt.OnClickHandler += action;
                break;
            case Define.UIEvent.PointerDown:
                evt.OnPointerDownHandler -= action;
                evt.OnPointerDownHandler += action;
                break;
            case Define.UIEvent.PointerUp:
                evt.OnPointerUpHandler -= action;
                evt.OnPointerUpHandler += action;
                break;
            case Define.UIEvent.PointerEnter:
                evt.OnPointerEnterHandler -= action;
                evt.OnPointerEnterHandler += action;
                break;
            case Define.UIEvent.PointerExit:
                evt.OnPointerExitHandler -= action;
                evt.OnPointerExitHandler += action;
                break;
        }
    }
}
