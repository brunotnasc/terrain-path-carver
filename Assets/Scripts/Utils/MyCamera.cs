/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Sep 30 2018
/// ************************************************** ///

using UnityEngine;

namespace MyTerrainProject
{
    /// <summary>
    /// Controla a movimentação da câmera principal.
    /// Funciona de forma semelhante a um FPS Controller tradicional, mas oferece mais recursos para limitação do deslocamento e rotação da câmera.
    /// </summary>
    public class MyCamera : MonoBehaviour
    {
        #region PUBLIC ATTRIBUTES
        public static float SpeedIncreaseSmoothing = 2f;


        [Header("Parâmetros de controle de movimento")]
        [Tooltip("Velocidade de deslocamento da câmera")]
        public float moveSpeed = 1.0f;
        [Tooltip("Multiplicador de moveSpeed")]
        public float speedModifierValue = 3.0f;
        [Tooltip("Taxa de variação de moveSpeed")]
        public float acceleration = 3.0f;
        [Tooltip("Libera a movimentação pelo teclado independentemente de mouseMoveKey")]
        public bool freeMove = false; // movimentação livre pelo teclado

        [Header("Toggles de travas e limites")]
        [Tooltip("Ignora as travas de deslocamento e rotação (exceto preventUpsideDown)")]
        public bool ignoreAllLocks = false;
        [Tooltip("Ignora os limites de deslocamento")]
        public bool ignoreAllLimits = false;

        // A movimentação da câmera será restrita ao menor limite entre min/maxMove e moveRadius.
        // Por exemplo, se maxMove = (10, 10, 2) e moveRadius = (0, 0, 10), a câmera não poderá se mover
        // nos eixos x e y, e estará limitada ao valor máximo (mundo) de 2 no eixo z.
        [Header("Limites em coordenadas de mundo")]
        [Tooltip("Valores máximos das coordenadas da câmera em cada eixo")]
        public Vector3 maxMove = new Vector3(Mathf.Infinity, Mathf.Infinity, Mathf.Infinity);
        [Tooltip("Valores mínimos das coordenadas da câmera em cada eixo")]
        public Vector3 minMove = new Vector3(Mathf.NegativeInfinity, Mathf.NegativeInfinity, Mathf.NegativeInfinity);
        [Space]
        [Tooltip("Em relação à posição da câmera quando o script foi habilitado")]
        public Vector3 moveLimits = new Vector3(Mathf.Infinity, Mathf.Infinity, Mathf.Infinity);

        [Header("Travas de movimentação nos eixos locais da câmera")]
        public bool lockXMove = false;
        public bool lockYMove = false;
        public bool lockZMove = false;

        [Header("Parâmetros de controle do giro")]
        [Tooltip("Sensibilidade do mouse na rotação da câmera")]
        public float mouseSensitivity = 1.0f;
        [Tooltip("Libera a rotação pelo mouse independentemente de mouseLookKey")]
        public bool freeLook = false; // rotação livre pelo mouse
        [Space]
        public bool lockVLook = false;
        public bool lockHLook = false;
        [Space]
        [Tooltip("Evita que a câmera fique de de cabeça para baixo")]
        public bool preventUpsideDown = true;

        [Header("Controles da câmera - teclado")]
        public KeyCode forwardKey = KeyCode.W;
        public KeyCode backwardKey = KeyCode.S;
        public KeyCode leftKey = KeyCode.A;
        public KeyCode rightKey = KeyCode.D;
        public KeyCode upKey = KeyCode.E;
        public KeyCode downKey = KeyCode.Q;
        public KeyCode modifierKey = KeyCode.LeftShift;
        public KeyCode altModifierKey = KeyCode.LeftAlt;

        [Header("Controles da câmera - mouse")]
        public KeyCode mouseLookKey = KeyCode.Mouse1; // libera a rotação da câmera
        public KeyCode mouseMoveKey = KeyCode.Mouse2; // libera a movimentação da câmera
        [Space]
        [Tooltip("mouseLookKey também libera a movimentação pelo teclado")]
        public bool lookKeyEnablesKeyboardMovement = true; // liberar a rotação também libera a movimentação pelo teclado

        public Vector3 BasePosition { set { m_basePosition = value; } }

        #endregion

        #region PRIVATE ATTRIBUTES

        private Vector3 m_basePosition; // usado na verificação dos limites de deslocamento
        private float yaw; // rotação atual da câmera no eixo y
        private float pitch; // rotação atual da câmera no eixo x

        private bool fwdKey;
        private bool bwdKey;
        private bool lKey;
        private bool rKey;
        private bool uKey;
        private bool dKey;
        private bool speedModKey;
        private bool altModKey;
        private bool lookKey;
        private bool moveKey;
        private bool mouseMove;
        private bool keybMove;
        private float xAxis;
        private float yAxis;
        private float wheel;

        #endregion

        #region PRIVATE METHODS    
        /// <summary>
        /// Ações a serem executadas quando o script é ativado.
        /// </summary>
        private void OnEnable()
        {
            m_basePosition = transform.position;

            pitch = transform.rotation.eulerAngles.x;
            pitch = (pitch >= 180.0f) ? pitch - 360.0f : pitch; /// normalização devido à diferença entre quaternion e euler
            yaw = transform.rotation.eulerAngles.y;
        }

        /// <summary>
        /// Verifica a entrada do mouse e modifica o cursor de acordo.
        /// </summary>
        private void Update()
        {
            /// Get keyboard
            fwdKey  = Input.GetKey(forwardKey) && !bwdKey;
            bwdKey  = Input.GetKey(backwardKey) && !fwdKey;
            lKey    = Input.GetKey(leftKey) && !rKey;
            rKey    = Input.GetKey(rightKey) && !lKey;
            uKey    = Input.GetKey(upKey) && !dKey;
            dKey    = Input.GetKey(downKey) && !uKey;
            speedModKey  = Input.GetKey(modifierKey);
            altModKey    = Input.GetKey(altModifierKey);
            lookKey = Input.GetKey(mouseLookKey) && !moveKey;
            moveKey = Input.GetKey(mouseMoveKey) && !lookKey;

            /// Get mouse
            xAxis = Input.GetAxis("Mouse X");
            yAxis = Input.GetAxis("Mouse Y");
            wheel = Input.GetAxis("Mouse ScrollWheel");

            mouseMove = (xAxis != 0f || yAxis != 0f) && (lookKey || moveKey || freeLook);
            keybMove  = (fwdKey || bwdKey || lKey || rKey || uKey || dKey) && (freeMove || (lookKey && lookKeyEnablesKeyboardMovement));

            if (wheel != 0f) UpdateSpeed();
            if (mouseMove) HandleMouseInput();
            if (keybMove) HandleKeyboardInput();
        }
    
        /// <summary>
        /// Desloca e rotaciona a câmera pelo mouse.
        /// </summary>
        private void HandleMouseInput()
        {
            if (!moveKey && (freeLook || lookKey))
            {
                if (!lockHLook || ignoreAllLocks) yaw   += xAxis * mouseSensitivity;
                if (!lockVLook || ignoreAllLocks) pitch -= yAxis * mouseSensitivity;
                if (preventUpsideDown) pitch = Mathf.Clamp(pitch, -90.0f, 90.0f);
                transform.rotation = Quaternion.Euler(new Vector3(pitch, yaw, 0.0f));
            }
            if (moveKey)
            {
                Vector3 newPos = Vector3.zero;
                float finalSpeed = moveSpeed * Time.unscaledDeltaTime * (speedModKey ? speedModifierValue : 1.0f);

                if (!lockYMove || ignoreAllLocks) newPos += transform.up    * yAxis * finalSpeed;
                if (!lockXMove || ignoreAllLocks) newPos += transform.right * xAxis * finalSpeed;
            
                newPos += transform.position;
                newPos = ApplyConstraints(newPos);

                transform.position = newPos;
            }
        }

        /// <summary>
        /// Desloca a câmera pelo teclado.
        /// </summary>
        private void HandleKeyboardInput()
        {
            if (freeMove || (lookKeyEnablesKeyboardMovement && lookKey))
            {
                Vector3 newPos = Vector3.zero;
                float finalSpeed = moveSpeed * Time.unscaledDeltaTime * (speedModKey ? speedModifierValue : 1.0f);

                /// Right / Left
                if (!lockXMove || ignoreAllLocks)
                {
                    if (rKey)      newPos += transform.right *  finalSpeed;
                    else if (lKey) newPos += transform.right * -finalSpeed;
                }
                /// Forward / Backward
                if (!lockZMove || ignoreAllLocks)
                {
                    if (fwdKey)      newPos += transform.forward *  finalSpeed;
                    else if (bwdKey) newPos += transform.forward * -finalSpeed;
                }
                /// Up / Down
                if (!lockYMove || ignoreAllLocks)
                {
                    if (uKey)      newPos += transform.up *  finalSpeed;
                    else if (dKey) newPos += transform.up * -finalSpeed;
                }
            
                newPos += transform.position;
                newPos = ApplyConstraints(newPos);
            
                transform.position = newPos;
            }
        }

        /// <summary>
        /// Aplica os limites de deslocamento.
        /// </summary>
        /// <param name="position">Valores a serem restringidos</param>
        /// <returns>Valores restringidos no intervalo dos limites (<c>min/maxMove</c> e <c>moveRadius</c>)</returns>
        private Vector3 ApplyConstraints(Vector3 position)
        {
            if (ignoreAllLimits) return position;

            position.x = Mathf.Clamp(position.x,
                                   Mathf.Max(minMove.x, m_basePosition.x - moveLimits.x),
                                   Mathf.Min(maxMove.x, m_basePosition.x + moveLimits.x));
            position.y = Mathf.Clamp(position.y,
                                   Mathf.Max(minMove.y, m_basePosition.y - moveLimits.y),
                                   Mathf.Min(maxMove.y, m_basePosition.y + moveLimits.y));
            position.z = Mathf.Clamp(position.z,
                                   Mathf.Max(minMove.z, m_basePosition.z - moveLimits.z),
                                   Mathf.Min(maxMove.z, m_basePosition.z + moveLimits.z));

            return position;
        }

        /// <summary>
        /// Changes the camera moveSpeed and mouseSensitivity
        /// </summary>
        private void UpdateSpeed()
        {
            if (altModKey)
            {
                mouseSensitivity += wheel;
                mouseSensitivity = Mathf.Max(mouseSensitivity, 0.0f);
            }
            else
            {
                moveSpeed += wheel * Mathf.Min(Mathf.Exp(moveSpeed - SpeedIncreaseSmoothing) + 0.1f, acceleration) * (speedModKey ? speedModifierValue : 1f);
                moveSpeed = Mathf.Clamp(moveSpeed, 0.1f, 100000f);
            }
        }

        /// <summary>
        /// Limites das propriedades do script
        /// </summary>
        private void OnValidate()
        {
            moveSpeed = Mathf.Clamp(moveSpeed, 0.1f, 100000f);
            speedModifierValue = Mathf.Max(speedModifierValue, 0.0f);
            mouseSensitivity = Mathf.Max(mouseSensitivity, 0.0f);
            minMove = Vector3.Min(minMove, maxMove);
        }

        #endregion

        #region PUBLIC METHODS

        /// <summary>
        /// Reseta todos os limites.
        /// </summary>
        public void ResetLimitValues()
        {
            maxMove = new Vector3(Mathf.Infinity, Mathf.Infinity, Mathf.Infinity);
            minMove = new Vector3(Mathf.NegativeInfinity, Mathf.NegativeInfinity, Mathf.NegativeInfinity);
            moveLimits = new Vector3(Mathf.Infinity, Mathf.Infinity, Mathf.Infinity);
        }

        #endregion
    }
}
