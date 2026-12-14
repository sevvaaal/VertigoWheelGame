using System.Collections;
using UnityEngine;

namespace Vertigo.UI
{
    public interface IWheelView
    {
        Vector3 GetSlicePosition(int sliceIndex);

        IEnumerator PlayWinEffectCoroutine(int sliceIndex);

        IEnumerator PlayBombShakeCoroutine();
    }
}
