using System.Collections;
using UnityEngine;

namespace Vertigo.UI
{
    public interface IRewardFlyEffect
    {
        IEnumerator FlyCoroutine(Sprite icon, Vector3 fromWorldPosition, Transform target);
    }
}
