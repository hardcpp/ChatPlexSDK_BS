using System.Linq;
using CP_SDK.UI;
using UnityEngine;
using VRUIControls;

namespace CP_SDK_BS.UI.DefaultComponentsOverrides.Subs
{
    /// <summary>
    /// Floating panel mover
    /// </summary>
    internal class SubFloatingPanelMover : MonoBehaviour
    {
        protected const  float        MinScrollDistance = 0.25f;
        protected const  float        MaxLaserDistance  = 50f;
        private readonly RaycastHit[] m_RaycastBuffer   = new RaycastHit[10];

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private BS_CFloatingPanel           m_FloatingPanel;
        private FirstPersonFlyingController m_FPFC;
        private VRController                m_GrabbingController;
        private Vector3                     m_GrabPosition;
        private Quaternion                  m_GrabRotation;
        private VRPointer                   m_VRPointer;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On component creation
        /// </summary>
        private void Awake()
        {
            m_VRPointer = GetComponent<VRPointer>();
            m_FPFC      = Resources.FindObjectsOfTypeAll<FirstPersonFlyingController>().FirstOrDefault();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On frame
        /// </summary>
        private void Update()
        {
            bool l_IsFPFC = IsFPFC();

            VRController l_VRController = m_VRPointer?.lastSelectedVrController;
            Transform    l_VRControllerTransform = l_VRController?.transform;
            bool         l_ButtonDown = l_VRController?.triggerValue > 0.9f || (l_IsFPFC && Input.GetMouseButton(0));

            if (l_VRController != null && l_ButtonDown)
            {
                if (m_GrabbingController)
                    return;

                int l_HitCount = Physics.RaycastNonAlloc(l_VRController.viewAnchorTransform.position,
                                                         l_VRController.viewAnchorTransform.forward,
                                                         m_RaycastBuffer,
                                                         MaxLaserDistance,
                                                         1 << UISystem.UILayer);

                for (int l_I = 0; l_I < l_HitCount; ++l_I)
                {
                    var l_SubFloatingPanelMoverHandle =
                        m_RaycastBuffer[l_I].transform?.GetComponent<SubFloatingPanelMoverHandle>();
                    if (!l_SubFloatingPanelMoverHandle)
                        continue;


                    m_FloatingPanel = l_SubFloatingPanelMoverHandle.FloatingPanel;
                    m_GrabbingController = l_VRController;
                    m_GrabPosition = l_VRControllerTransform.InverseTransformPoint(m_FloatingPanel.RTransform.position);
                    m_GrabRotation = Quaternion.Inverse(l_VRControllerTransform.rotation) *
                                     m_FloatingPanel.RTransform.rotation;

                    m_FloatingPanel.FireOnGrab();
                    break;
                }
            }

            if (m_GrabbingController && !l_ButtonDown)
            {
                m_FloatingPanel.FireOnRelease();

                m_FloatingPanel      = null;
                m_GrabbingController = null;
            }
        }

        /// <summary>
        /// On frame (late)
        /// </summary>
        private void LateUpdate()
        {
            if (!m_GrabbingController)
                return;

            float l_Delta = m_GrabbingController.thumbstick.y * Time.unscaledDeltaTime;
            if (m_GrabPosition.magnitude > MinScrollDistance) m_GrabPosition -= Vector3.forward * l_Delta;
            else m_GrabPosition -= Vector3.forward * Mathf.Clamp(l_Delta, float.MinValue, 0f);

            RectTransform l_RTransform          = m_FloatingPanel.RTransform;
            Transform     l_ControllerTransform = m_GrabbingController.transform;

            Vector3    l_RealPosition = l_ControllerTransform.TransformPoint(m_GrabPosition);
            Quaternion l_RealRotation = l_ControllerTransform.rotation * m_GrabRotation;

            l_RTransform.position = Vector3.Lerp(l_RTransform.position, l_RealPosition, 10f * Time.unscaledDeltaTime);
            l_RTransform.rotation =
                Quaternion.Slerp(l_RTransform.rotation, l_RealRotation, 5f * Time.unscaledDeltaTime);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On component destroy
        /// </summary>
        private void OnDestroy()
        {
            m_VRPointer          = null;
            m_FloatingPanel      = null;
            m_GrabbingController = null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Is in FPFC
        /// </summary>
        /// <returns></returns>
        private bool IsFPFC()
        {
            if (m_FPFC != null)
                return m_FPFC.enabled;

            return false;
        }
    }
}
