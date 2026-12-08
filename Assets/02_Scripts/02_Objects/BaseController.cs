using UnityEngine;

public class BaseController : MonoBehaviour
{
    public Define.GameObjectType ObjectType { get; protected set; }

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

    void Update()
    {
        UpdateController();
    }

    void FixedUpdate()
    {
        FixedUpdateController();
    }

    public virtual void UpdateController() { }
    public virtual void FixedUpdateController() { }

    protected bool IsValidCheck(BaseController target)
    {
        if (!target.IsValid())
            return false;
        if (!this.IsValid())
            return false;

        return true;
    }

    protected bool TryGetValidController<T>(Collision collision, out T target) where T : BaseController
    {
        target = null;

        if (!this.IsValid() || collision == null)
            return false;

        target = collision.gameObject.GetComponentInParent<T>();
        if (!target.IsValid())
            return false;

        return true;
    }

    protected bool TryGetValidController<T>(Collider other, out T target) where T : BaseController
    {
        target = null;

        if (!this.IsValid() || other == null)
            return false;

        target = other.gameObject.GetComponentInParent<T>();
        if (!target.IsValid())
            return false;

        return true;
    }
}
