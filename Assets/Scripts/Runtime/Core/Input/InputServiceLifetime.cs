using System;
using UnityEngine;
using Zenject;

namespace SkyDuet.Core.Input
{
    // Ensures input actions are disabled and cleaned up when the scene is unloaded
    public class InputServiceLifetime : MonoBehaviour
    {
        private IDisposable _disposableInput;

        [Inject]
        public void Construct(IInputService inputService)
        {
            _disposableInput = inputService as IDisposable;
        }

        private void OnDestroy()
        {
            try
            {
                _disposableInput?.Dispose();
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
            finally
            {
                _disposableInput = null;
            }
        }
    }
}
