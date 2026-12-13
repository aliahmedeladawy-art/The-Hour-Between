using System.Collections;
using Oculus.Interaction;
using UnityEngine;

namespace HoursBetween
{
    [RequireComponent(typeof(Rigidbody), typeof(Grabbable))]
    public sealed class DiningPickup : MonoBehaviour
    {
        public Rigidbody body;
        public Grabbable grabbable;
        public bool returnOnRelease = true;
        Vector3 position;
        Quaternion rotation;

        public void RememberPlace()
        {
            position = transform.localPosition;
            rotation = transform.localRotation;
        }

        public void Released()
        {
            if (isActiveAndEnabled && returnOnRelease) StartCoroutine(ReturnAfterDetach());
        }

        IEnumerator ReturnAfterDetach()
        {
            yield return null;
            if (grabbable.SelectingPointsCount == 0) ReturnHome();
        }

        public void ReturnHome()
        {
            if (TryGetComponent<DiningTarget>(out var target)) target.Play(target.putBackSound);
            transform.SetLocalPositionAndRotation(position, rotation);
            body.position = transform.position;
            body.rotation = transform.rotation;
        }
    }
}
