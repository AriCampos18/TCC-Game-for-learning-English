// using UnityEngine;

// public class FirstPlayerController : MonoBehaviour
// {
//     public float speed = 5f;
//     public float mouseSensitivity = 2f;
//     public float jumpHeight = 1.5f;
//     public float gravity = -15f;

//     public AudioSource audioPassos;
//     public AudioClip somPasso;

//     private float timerPasso;
//     public float intervaloPasso = 0.5f;

//     public Transform playerCamera;

//     [Header("Animação")]
//     public Animator animator;

//     private CharacterController controller;
//     private float cameraRotationX = 0f;
//     private float velocityY = 0f;

//     private bool controleAtivo = true;

//     void Start()
//     {
//         controller = GetComponent<CharacterController>();
//         Time.timeScale = 1;

//         Cursor.lockState = CursorLockMode.Locked;
//         Cursor.visible = false;
//     }

//     void Update()
//     {
//         if (controleAtivo && !ModoJogoManager.Instance.uiMode)
//         {
//             // MOVIMENTO
//             float x = Input.GetAxis("Horizontal");
//             float z = Input.GetAxis("Vertical");

//             bool andando = Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f;
//             if (andando && controller.isGrounded)
//             {
//                 timerPasso += Time.deltaTime;

//                 if (timerPasso >= intervaloPasso)
//                 {
//                     if (audioPassos != null && somPasso != null)
//                     {
//                         audioPassos.PlayOneShot(somPasso);
//                     }

//                     timerPasso = 0f;
//                 }
//             }
//             else
//             {
//                 timerPasso = intervaloPasso;

//                 if (audioPassos != null && audioPassos.isPlaying)
//                 {
//                     audioPassos.Stop();
//                 }
//             }

//             Vector3 move = transform.TransformDirection(new Vector3(x, 0, z));
//             move *= speed;

//             // ANIMAÇÃO
//             andando = Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f;

//             if (animator != null)
//             {
//                 animator.SetBool("andando", andando);
//             }

//             // Gravidade
//             if (controller.isGrounded && velocityY < 0)
//             {
//                 velocityY = -2f;
//             }

//             velocityY += gravity * Time.deltaTime;
//             move.y = velocityY;

//             controller.Move(move * Time.deltaTime);

//             // MOUSE
//             float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
//             float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

//             transform.Rotate(Vector3.up * mouseX);

//             cameraRotationX -= mouseY;
//             cameraRotationX = Mathf.Clamp(cameraRotationX, -80f, 80f);

//             playerCamera.localRotation = Quaternion.Euler(cameraRotationX, 0f, 0f);
//         }
//         else
//         {
//             if (animator != null)
//             {
//                 animator.SetBool("andando", false);
//             }
//         }
//     }

//     public void SincronizarRotacaoInterna()
//     {
//         float angulo = playerCamera.localEulerAngles.x;

//         if (angulo > 180f) angulo -= 360f;

//         cameraRotationX = angulo;
//     }

//     public void AtivarControle()
//     {
//         controleAtivo = true;

//         if (ModoJogoManager.Instance != null)
//             ModoJogoManager.Instance.uiMode = false;

//         Cursor.lockState = CursorLockMode.Locked;
//         Cursor.visible = false;

//         Debug.Log("Controle ativado. controleAtivo=true, uiMode=false");
//     }

//     public void DesativarControle()
//     {
//         controleAtivo = false;

//         if (animator != null)
//         {
//             animator.SetBool("andando", false);
//         }

//         if (audioPassos != null)
//         {
//             audioPassos.Stop();
//         }

//         timerPasso = 0f;

//         Cursor.lockState = CursorLockMode.None;
//         Cursor.visible = true;
//     }
// }

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

public class FirstPlayerController : MonoBehaviour
{
    [Header("Movimentação PC")]
    public float speed = 7f;
    public float mouseSensitivity = 2f;
    public float jumpHeight = 1.5f;
    public float gravity = -15f;

    [Header("Movimentação VR")]
    [Tooltip("Ação do analógico esquerdo usada apenas para detectar movimento e atualizar áudio/animação no VR.")]
    public InputActionReference vrMoveAction;

    [Header("Áudio")]
    public AudioSource audioPassos;
    public AudioClip somPasso;
    [SerializeField] private AudioClip somPassoRV;
    public float intervaloPasso = 0.5f;

    [Header("Câmera e animação")]
    public Transform playerCamera;
    public Animator animator;

    private CharacterController controller;
    private float cameraRotationX;
    private float velocityY;
    private float timerPasso;
    private bool controleAtivo = true;
    internal bool ControleAtivo => controleAtivo;
    private bool olharSemMover;
    internal bool OlharSemMoverDiagnostico => olharSemMover;

    internal void PermitirOlharSemMover(bool permitir)
    {
        olharSemMover = permitir;
    }

    [SerializeField, Min(0.3f)] private float intervaloPassosRV = 0.55f;
    private float proximoPassoRV;
    private int visitaPassosDiagnosticada = -1;

    private bool ModoVR => XRSettings.isDeviceActive;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        Time.timeScale = 1f;
        AtualizarCursor();
    }

    private void Update()
    {
        var modoJogo = ModoJogoManager.Instance;
        bool modoInterface = modoJogo != null && modoJogo.uiMode;
        bool enquadramentoLogin = modoJogo != null && modoJogo.EnquadramentoLoginAtivo;
        bool transicaoRefeicao = InteracaoRestaurant.EmTransicaoRefeicao;
        InteracaoRestaurant.DiagnosticarOlhar(this, false, Vector2.zero, mouseSensitivity);
        if (!ModoVR && modoJogo != null && modoJogo.SelecaoDeCenarioAberta)
        {
            PararMovimentoVisual();
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                AtualizarCursor();
            return;
        }
        if (transicaoRefeicao || !controleAtivo || modoInterface || enquadramentoLogin)
        {
            PararMovimentoVisual();
            if (!controleAtivo && !modoInterface && !enquadramentoLogin && olharSemMover && !ModoVR)
                AtualizarOlharDesktop();
            return;
        }

        if (ModoVR)
            AtualizarModoVR();
        else
            AtualizarModoPC();
    }

    private void AtualizarModoPC()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        bool andando = new Vector2(x, z).sqrMagnitude > 0.01f;
        AtualizarPassos(andando);
        AtualizarAnimacao(andando);

        if (controller != null)
        {
            Vector3 move = transform.TransformDirection(new Vector3(x, 0f, z)) * speed;

            if (controller.isGrounded && velocityY < 0f)
                velocityY = -2f;

            velocityY += gravity * Time.deltaTime;
            move.y = velocityY;
            controller.Move(move * Time.deltaTime);
        }

        AtualizarOlharDesktop();
    }

    private void AtualizarOlharDesktop()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraRotationX -= mouseY;
        cameraRotationX = Mathf.Clamp(cameraRotationX, -80f, 80f);

        if (playerCamera != null)
            playerCamera.localRotation = Quaternion.Euler(cameraRotationX, 0f, 0f);
        InteracaoRestaurant.DiagnosticarOlhar(this, true, new Vector2(mouseX, mouseY));
    }

    private void AtualizarModoVR()
    {
        Vector2 movimento = vrMoveAction != null && vrMoveAction.action != null
            ? vrMoveAction.action.ReadValue<Vector2>() : Vector2.zero;
        bool andando = movimento.sqrMagnitude > 0.01f;
        if (andando && controller != null && controller.isGrounded && Time.time >= proximoPassoRV
            && audioPassos != null && somPassoRV != null && !audioPassos.isPlaying)
        {
            proximoPassoRV = Time.time + intervaloPassosRV;
            audioPassos.PlayOneShot(somPassoRV);
            if (visitaPassosDiagnosticada != SessaoCenario.Atual.Versao)
            {
                visitaPassosDiagnosticada = SessaoCenario.Atual.Versao;
                var modo = ModoJogoManager.Instance;
                if (modo != null) modo.DiagnosticarFonteAudioRV("passos", audioPassos, somPassoRV);
            }
        }
        var gerenciador = ModoJogoManager.Instance;
        if (gerenciador != null) gerenciador.DiagnosticarRenderizacaoAoAndarRV(andando);
        AtualizarAnimacao(andando);
    }

    private void AtualizarPassos(bool andando)
    {
        bool noChao = controller == null || controller.isGrounded;
        if (andando && noChao)
        {
            timerPasso += Time.deltaTime;
            if (timerPasso >= intervaloPasso)
            {
                if (audioPassos != null && somPasso != null)
                    audioPassos.PlayOneShot(somPasso);
                timerPasso = 0f;
            }
        }
        else
        {
            timerPasso = intervaloPasso;
            if (audioPassos != null && audioPassos.isPlaying)
                audioPassos.Stop();
        }
    }

    private void AtualizarAnimacao(bool andando)
    {
        if (animator != null)
            animator.SetBool("andando", andando);
    }

    private void PararMovimentoVisual()
    {
        AtualizarAnimacao(false);

        if (!ModoVR && audioPassos != null && audioPassos.isPlaying)
            audioPassos.Stop();

        timerPasso = 0f;
    }

    public void SincronizarRotacaoInterna()
    {
        if (playerCamera == null || ModoVR)
            return;

        float angulo = playerCamera.localEulerAngles.x;
        if (angulo > 180f)
            angulo -= 360f;

        cameraRotationX = angulo;
    }

    public void AtivarControle()
    {
        controleAtivo = true;

        if (ModoJogoManager.Instance != null)
            ModoJogoManager.Instance.uiMode = false;

        AtualizarCursor();
        InteracaoRestaurant.DiagnosticarChamadaCamera("AtivarControle");
        Debug.Log("Controle ativado.");
    }

    public void DesativarControle()
    {
        controleAtivo = false;
        PararMovimentoVisual();
        AtualizarCursor();
        InteracaoRestaurant.DiagnosticarChamadaCamera("DesativarControle");
    }

    private void AtualizarCursor()
    {
        if (ModoVR)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            return;
        }

        var modoJogo = ModoJogoManager.Instance;
        bool cursorLivre = (!controleAtivo && !olharSemMover)
            || (modoJogo != null && (modoJogo.uiMode || modoJogo.SelecaoDeCenarioAberta));
        Cursor.lockState = cursorLivre ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = cursorLivre;
    }
}
