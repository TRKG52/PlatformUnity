#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using System;
using System.IO;
using System.Reflection;

public class SideView2DSpriteAnimatorBuilder : EditorWindow
{
    private const string PendingSetupKey = "SideView2DSpriteAnimatorBuilder_Pending";

    [MenuItem("Tools/2D SideView Sprite Action/전체 에셋 & 씬 자동 생성 (Unity 6 New Input System)")]
    public static void BuildAll()
    {
        if (!EditorUtility.DisplayDialog(
            "Unity 6 2D 사이드뷰 스프라이트 전투 자동 생성",
            "다음 항목을 모두 자동 생성합니다:\n" +
            "1. New Input System (.inputactions 에셋 + C# 래퍼)\n" +
            "2. 2D Sprite 캐릭터(머리/몸통/오른팔·검/왼팔/오른다리/왼다리 계층)\n" +
            "3. Locomotion Blend Tree (Idle-Walk-Run) + 상체/팔 전용 AvatarMask 공격 레이어 AnimatorController\n" +
            "4. 플레이어·몬스터 프리팹 및 테스트 씬\n\n진행하시겠습니까?",
            "생성", "취소"))
        {
            return;
        }

        EnsureFolders();
        Create2DSprites();
        CreateInputActionsAsset();
        WriteRuntimeScripts();

        EditorPrefs.SetBool(PendingSetupKey, true);
        AssetDatabase.Refresh();

        if (!EditorApplication.isCompiling)
        {
            OnAfterCompile();
        }
    }

    [UnityEditor.Callbacks.DidReloadScripts]
    private static void OnAfterCompile()
    {
        if (!EditorPrefs.GetBool(PendingSetupKey, false)) return;
        EditorPrefs.DeleteKey(PendingSetupKey);
        BuildAnimatorAndScene();
    }

    private static Type FindRuntimeType(string typeName)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(typeName);
            if (t != null) return t;
        }
        return null;
    }

    private static void SetField(Component comp, string fieldName, object value)
    {
        if (comp == null) return;
        FieldInfo f = comp.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        if (f != null) f.SetValue(comp, value);
    }

    private static void EnsureFolders()
    {
        string[] folders = {
            "Assets/Scripts",
            "Assets/Input",
            "Assets/Sprites",
            "Assets/Animations",
            "Assets/Prefabs",
            "Assets/Scenes"
        };

        foreach (var f in folders)
        {
            if (!AssetDatabase.IsValidFolder(f))
            {
                string parent = Path.GetDirectoryName(f).Replace("\\", "/");
                string name = Path.GetFileName(f);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }

    private static void Create2DSprites()
    {
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Body.png", 64, 96, new Color(0.22f, 0.72f, 0.98f, 1f));
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Head.png", 64, 64, new Color(0.95f, 0.85f, 0.75f, 1f));
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Limb.png", 32, 80, new Color(0.18f, 0.55f, 0.85f, 1f));
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Sword.png", 96, 24, new Color(1f, 0.85f, 0.2f, 1f));
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Enemy.png", 72, 96, new Color(0.92f, 0.25f, 0.3f, 1f));
        CreateSolidSpriteTexture("Assets/Sprites/Sprite_Ground.png", 128, 64, new Color(0.26f, 0.29f, 0.34f, 1f));
    }

    private static void CreateSolidSpriteTexture(string assetPath, int width, int height, Color fillColor)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool isBorder = (x < 2 || x >= width - 2 || y < 2 || y >= height - 2);
                pixels[y * width + x] = isBorder ? fillColor * 0.65f : fillColor;
                pixels[y * width + x].a = 1f;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        byte[] pngData = tex.EncodeToPNG();
        File.WriteAllBytes(assetPath, pngData);
        DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }
    }

    private static void CreateInputActionsAsset()
    {
        string inputJson = @"{
    ""name"": ""PlayerSideViewControls"",
    ""maps"": [
        {
            ""name"": ""Gameplay"",
            ""id"": ""a1b2c3d4-1111-2222-3333-444455556666"",
            ""actions"": [
                {
                    ""name"": ""Move"",
                    ""type"": ""Value"",
                    ""id"": ""11111111-aaaa-bbbb-cccc-000000000001"",
                    ""expectedControlType"": ""Axis"",
                    ""processors"": """",
                    ""interactions"": """",
                    ""initialStateCheck"": true
                },
                {
                    ""name"": ""Run"",
                    ""type"": ""Button"",
                    ""id"": ""11111111-aaaa-bbbb-cccc-000000000002"",
                    ""expectedControlType"": """",
                    ""processors"": """",
                    ""interactions"": """",
                    ""initialStateCheck"": false
                },
                {
                    ""name"": ""Jump"",
                    ""type"": ""Button"",
                    ""id"": ""11111111-aaaa-bbbb-cccc-000000000003"",
                    ""expectedControlType"": """",
                    ""processors"": """",
                    ""interactions"": """",
                    ""initialStateCheck"": false
                },
                {
                    ""name"": ""Attack"",
                    ""type"": ""Button"",
                    ""id"": ""11111111-aaaa-bbbb-cccc-000000000004"",
                    ""expectedControlType"": """",
                    ""processors"": """",
                    ""interactions"": """",
                    ""initialStateCheck"": false
                },
                {
                    ""name"": ""Restart"",
                    ""type"": ""Button"",
                    ""id"": ""11111111-aaaa-bbbb-cccc-000000000005"",
                    ""expectedControlType"": """",
                    ""processors"": """",
                    ""interactions"": """",
                    ""initialStateCheck"": false
                }
            ],
            ""bindings"": [
                {
                    ""name"": ""AD"",
                    ""id"": ""22222222-0001-0001-0001-000000000001"",
                    ""path"": ""1DAxis"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": true,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": ""negative"",
                    ""id"": ""22222222-0001-0001-0001-000000000002"",
                    ""path"": ""<Keyboard>/a"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": true
                },
                {
                    ""name"": ""positive"",
                    ""id"": ""22222222-0001-0001-0001-000000000003"",
                    ""path"": ""<Keyboard>/d"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": true
                },
                {
                    ""name"": ""Arrows"",
                    ""id"": ""22222222-0001-0001-0001-000000000004"",
                    ""path"": ""1DAxis"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": true,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": ""negative"",
                    ""id"": ""22222222-0001-0001-0001-000000000005"",
                    ""path"": ""<Keyboard>/leftArrow"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": true
                },
                {
                    ""name"": ""positive"",
                    ""id"": ""22222222-0001-0001-0001-000000000006"",
                    ""path"": ""<Keyboard>/rightArrow"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Move"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": true
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0002-0001-0001-000000000001"",
                    ""path"": ""<Keyboard>/leftShift"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Run"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0003-0001-0001-000000000001"",
                    ""path"": ""<Keyboard>/space"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Jump"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0003-0001-0001-000000000002"",
                    ""path"": ""<Keyboard>/w"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Jump"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0004-0001-0001-000000000001"",
                    ""path"": ""<Mouse>/leftButton"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Attack"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0004-0001-0001-000000000002"",
                    ""path"": ""<Keyboard>/j"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Attack"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                },
                {
                    ""name"": """",
                    ""id"": ""22222222-0005-0001-0001-000000000001"",
                    ""path"": ""<Keyboard>/r"",
                    ""interactions"": """",
                    ""processors"": """",
                    ""groups"": """",
                    ""action"": ""Restart"",
                    ""isComposite"": false,
                    ""isPartOfComposite"": false
                }
            ]
        }
    ],
    ""controlSchemes"": []
}";
        File.WriteAllText("Assets/Input/PlayerSideViewControls.inputactions", inputJson);
    }

    private static void WriteRuntimeScripts()
    {
        string playerScript = @"using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerSpriteController : MonoBehaviour
{
    [Header(""New Input System Asset"")]
    public InputActionAsset inputActions;

    [Header(""Locomotion & Combat"")]
    public float walkSpeed = 4.5f;
    public float runSpeed = 8.0f;
    public float jumpForce = 11.5f;
    public float blendDampTime = 0.1f;

    [Header(""Stats"")]
    public int maxHp = 100;
    public int currentHp = 100;
    public int attackDamage = 30;
    public float attackRange = 1.6f;

    [Header(""References"")]
    public Animator animator;
    public LayerMask groundLayer;
    public LayerMask enemyLayer;

    private Rigidbody2D rb;
    private InputAction moveAction;
    private InputAction runAction;
    private InputAction jumpAction;
    private InputAction attackAction;
    private InputAction restartAction;

    private float moveInput;
    private bool isRunning;
    private bool isGrounded;
    private bool isDead;
    private int facingDir = 1;

    private static readonly int SpeedHash = Animator.StringToHash(""Speed"");
    private static readonly int AttackHash = Animator.StringToHash(""Attack"");
    private static readonly int HitHash = Animator.StringToHash(""Hit"");
    private static readonly int DeathHash = Animator.StringToHash(""Death"");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        if (animator == null) animator = GetComponent<Animator>();

        SetupNewInputSystem();
    }

    private void SetupNewInputSystem()
    {
        if (inputActions != null)
        {
            var map = inputActions.FindActionMap(""Gameplay"", true);
            moveAction = map.FindAction(""Move"", true);
            runAction = map.FindAction(""Run"", true);
            jumpAction = map.FindAction(""Jump"", true);
            attackAction = map.FindAction(""Attack"", true);
            restartAction = map.FindAction(""Restart"", true);
        }
        else
        {
            moveAction = new InputAction(""Move"", InputActionType.Value);
            moveAction.AddCompositeBinding(""1DAxis"")
                .With(""Negative"", ""<Keyboard>/a"")
                .With(""Positive"", ""<Keyboard>/d"");
            runAction = new InputAction(""Run"", InputActionType.Button, ""<Keyboard>/leftShift"");
            jumpAction = new InputAction(""Jump"", InputActionType.Button, ""<Keyboard>/space"");
            attackAction = new InputAction(""Attack"", InputActionType.Button, ""<Mouse>/leftButton"");
            restartAction = new InputAction(""Restart"", InputActionType.Button, ""<Keyboard>/r"");
        }
    }

    private void OnEnable()
    {
        moveAction.Enable();
        runAction.Enable();
        jumpAction.Enable();
        attackAction.Enable();
        restartAction.Enable();

        jumpAction.performed += OnJumpPerformed;
        attackAction.performed += OnAttackPerformed;
        restartAction.performed += OnRestartPerformed;
    }

    private void OnDisable()
    {
        jumpAction.performed -= OnJumpPerformed;
        attackAction.performed -= OnAttackPerformed;
        restartAction.performed -= OnRestartPerformed;

        moveAction.Disable();
        runAction.Disable();
        jumpAction.Disable();
        attackAction.Disable();
        restartAction.Disable();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead || !isGrounded) return;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead) return;
        animator.SetTrigger(AttackHash);
        PerformMeleeHit();
    }

    private void OnRestartPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void Update()
    {
        if (isDead) return;

        isGrounded = Physics2D.Raycast(transform.position, Vector2.down, 1.15f, groundLayer);
        moveInput = moveAction.ReadValue<float>();
        isRunning = runAction.IsPressed();

        if (Mathf.Abs(moveInput) > 0.05f)
        {
            facingDir = moveInput > 0f ? 1 : -1;
            transform.localScale = new Vector3(facingDir, 1f, 1f);
        }

        float targetBlendSpeed = 0f;
        if (Mathf.Abs(moveInput) > 0.05f)
        {
            targetBlendSpeed = isRunning ? 1.0f : 0.5f;
        }

        animator.SetFloat(SpeedHash, targetBlendSpeed, blendDampTime, Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float currentMoveSpeed = isRunning ? runSpeed : walkSpeed;
        rb.linearVelocity = new Vector2(moveInput * currentMoveSpeed, rb.linearVelocity.y);
    }

    private void PerformMeleeHit()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.6f), 0f);
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackRange * 0.65f, enemyLayer);
        foreach (var hit in hits)
        {
            var monster = hit.GetComponent<MonsterSpriteEnemy>();
            if (monster != null)
            {
                monster.TakeDamage(attackDamage, facingDir);
            }
        }
    }

    public void TakeDamage(int damage, int knockbackDir)
    {
        if (isDead) return;

        currentHp = Mathf.Max(0, currentHp - damage);
        rb.linearVelocity = new Vector2(knockbackDir * 4.5f, 3f);

        if (currentHp <= 0)
        {
            isDead = true;
            animator.SetTrigger(DeathHash);
        }
        else
        {
            animator.SetTrigger(HitHash);
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(15, 15, 430, 105), ""Unity 6 New Input System | 2D Sprite Locomotion + AvatarMask"");
        GUI.Label(new Rect(25, 40, 410, 22), $""HP: {currentHp} / {maxHp}  |  UpperBody Attack Mask Active (Move while Attacking!)"");
        GUI.Label(new Rect(25, 62, 410, 22), ""Move: A/D or Arrows | Run: LeftShift | Jump: Space | Attack: LeftClick / J"");
        if (isDead)
        {
            GUI.Label(new Rect(25, 84, 410, 22), ""[DEFEATED] Press R (New Input System) to Restart"");
        }
    }
}
";
        File.WriteAllText("Assets/Scripts/PlayerSpriteController.cs", playerScript);

        string monsterScript = @"using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class MonsterSpriteEnemy : MonoBehaviour
{
    public int maxHp = 60;
    public int currentHp = 60;
    public float moveSpeed = 2.8f;
    public float detectRange = 8f;
    public float attackRange = 1.3f;
    public int attackDamage = 15;
    public float attackCooldown = 1.4f;

    private Rigidbody2D rb;
    private Transform playerTarget;
    private SpriteRenderer spriteRenderer;
    private float cooldownTimer;
    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        var player = FindFirstObjectByType<PlayerSpriteController>();
        if (player != null) playerTarget = player.transform;
    }

    private void Update()
    {
        if (isDead || playerTarget == null) return;
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        float dx = playerTarget.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        int dir = dx >= 0f ? 1 : -1;

        transform.localScale = new Vector3(dir, 1f, 1f);

        if (dist <= attackRange)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (cooldownTimer <= 0f)
            {
                cooldownTimer = attackCooldown;
                var player = playerTarget.GetComponent<PlayerSpriteController>();
                if (player != null) player.TakeDamage(attackDamage, dir);
            }
        }
        else if (dist <= detectRange)
        {
            rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public void TakeDamage(int damage, int knockbackDir)
    {
        if (isDead) return;
        currentHp = Mathf.Max(0, currentHp - damage);
        rb.linearVelocity = new Vector2(knockbackDir * 4.5f, 3.5f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            Invoke(nameof(ResetColor), 0.12f);
        }

        if (currentHp <= 0)
        {
            isDead = true;
            GetComponent<Collider2D>().enabled = false;
            rb.simulated = false;
            transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Destroy(gameObject, 1.5f);
        }
    }

    private void ResetColor()
    {
        if (spriteRenderer != null && !isDead)
            spriteRenderer.color = new Color(0.92f, 0.25f, 0.3f, 1f);
    }
}
";
        File.WriteAllText("Assets/Scripts/MonsterSpriteEnemy.cs", monsterScript);

        string camScript = @"using UnityEngine;

public class CameraFollow2DSprite : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 1.2f, -10f);
    public float smoothSpeed = 6f;

    private void LateUpdate()
    {
        if (target == null) return;
        transform.position = Vector3.Lerp(transform.position, target.position + offset, Time.deltaTime * smoothSpeed);
    }
}
";
        File.WriteAllText("Assets/Scripts/CameraFollow2DSprite.cs", camScript);
    }

    private static void BuildAnimatorAndScene()
    {
        Type camFollowType = FindRuntimeType("CameraFollow2DSprite");
        Type playerCtrlType = FindRuntimeType("PlayerSpriteController");
        Type monsterType = FindRuntimeType("MonsterSpriteEnemy");

        if (camFollowType == null || playerCtrlType == null || monsterType == null)
        {
            Debug.LogError("[SideView2DSpriteAnimatorBuilder] 런타임 스크립트 컴파일이 아직 완료되지 않았습니다. 메뉴를 한 번 더 실행해 주세요.");
            return;
        }

        AnimationClip idleClip = CreateIdleClip("Assets/Animations/Anim_Idle.anim");
        AnimationClip walkClip = CreateLocomotionClip("Assets/Animations/Anim_Walk.anim", 1.0f, 25f, 0.05f);
        AnimationClip runClip = CreateLocomotionClip("Assets/Animations/Anim_Run.anim", 1.8f, 48f, 0.11f);
        AnimationClip attackClip = CreateUpperBodyAttackClip("Assets/Animations/Anim_UpperBody_Attack.anim");
        AnimationClip hitClip = CreateHitClip("Assets/Animations/Anim_Hit.anim");
        AnimationClip deathClip = CreateDeathClip("Assets/Animations/Anim_Death.anim");

        AvatarMask upperBodyMask = new AvatarMask();
        string[] maskPaths = {
            "",
            "Body",
            "Body/Head",
            "Body/RightArmPivot",
            "Body/RightArmPivot/RightArmSprite",
            "Body/RightArmPivot/SwordSprite",
            "Body/LeftArmPivot",
            "Body/LeftArmPivot/LeftArmSprite",
            "LeftLegPivot",
            "LeftLegPivot/LeftLegSprite",
            "RightLegPivot",
            "RightLegPivot/RightLegSprite"
        };
        bool[] maskActive = {
            true,
            true,
            true,
            true,
            true,
            true,
            true,
            true,
            false,
            false,
            false,
            false
        };

        upperBodyMask.transformCount = maskPaths.Length;
        for (int i = 0; i < maskPaths.Length; i++)
        {
            upperBodyMask.SetTransformPath(i, maskPaths[i]);
            upperBodyMask.SetTransformActive(i, maskActive[i]);
        }
        AssetDatabase.CreateAsset(upperBodyMask, "Assets/Animations/UpperBodyAttackMask.mask");

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/Player2DSpriteController.controller");
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
        BlendTree locomotionTree;
        AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out locomotionTree, 0);
        locomotionTree.blendType = BlendTreeType.Simple1D;
        locomotionTree.blendParameter = "Speed";
        locomotionTree.useAutomaticThresholds = false;
        locomotionTree.AddChild(idleClip, 0.0f);
        locomotionTree.AddChild(walkClip, 0.5f);
        locomotionTree.AddChild(runClip, 1.0f);
        baseSm.defaultState = locomotionState;

        AnimatorState hitState = baseSm.AddState("Hit");
        hitState.motion = hitClip;
        var anyToHit = baseSm.AddAnyStateTransition(hitState);
        anyToHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
        anyToHit.duration = 0.05f;
        var hitToLoco = hitState.AddTransition(locomotionState);
        hitToLoco.hasExitTime = true;
        hitToLoco.exitTime = 0.9f;
        hitToLoco.duration = 0.08f;

        AnimatorState deathState = baseSm.AddState("Death");
        deathState.motion = deathClip;
        var anyToDeath = baseSm.AddAnyStateTransition(deathState);
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");
        anyToDeath.duration = 0.05f;

        controller.AddLayer("UpperBodyAttackLayer");
        var layers = controller.layers;
        layers[1].avatarMask = upperBodyMask;
        layers[1].defaultWeight = 1.0f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine upperSm = controller.layers[1].stateMachine;
        AnimatorState emptyUpperState = upperSm.AddState("Empty");
        upperSm.defaultState = emptyUpperState;

        AnimatorState upperAttackState = upperSm.AddState("UpperBody_Attack");
        upperAttackState.motion = attackClip;

        var toAttack = emptyUpperState.AddTransition(upperAttackState);
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        toAttack.duration = 0.05f;
        toAttack.hasExitTime = false;

        var attackToEmpty = upperAttackState.AddTransition(emptyUpperState);
        attackToEmpty.hasExitTime = true;
        attackToEmpty.exitTime = 0.95f;
        attackToEmpty.duration = 0.08f;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        int groundLayer = EnsureLayer("Ground");
        int enemyLayer = EnsureLayer("Enemy");

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        var cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.0f;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.19f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        Component camFollow = camObj.AddComponent(camFollowType);

        GameObject ground = new GameObject("Ground");
        ground.layer = groundLayer;
        ground.transform.position = new Vector3(0f, -2.5f, 0f);
        ground.transform.localScale = new Vector3(25f, 1.5f, 1f);
        var groundSr = ground.AddComponent<SpriteRenderer>();
        groundSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Ground.png");
        ground.AddComponent<BoxCollider2D>();

        GameObject player = Create2DSpritePlayerHierarchy(controller, playerCtrlType);
        player.transform.position = new Vector3(-3.5f, 0f, 0f);
        Component playerCtrl = player.GetComponent(playerCtrlType);
        SetField(playerCtrl, "inputActions", AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/PlayerSideViewControls.inputactions"));
        SetField(playerCtrl, "groundLayer", (LayerMask)(1 << groundLayer));
        SetField(playerCtrl, "enemyLayer", (LayerMask)(1 << enemyLayer));

        SetField(camFollow, "target", player.transform);
        PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player_2DSprite.prefab");

        GameObject monster = new GameObject("Monster_2DSprite");
        monster.layer = enemyLayer;
        var mSr = monster.AddComponent<SpriteRenderer>();
        mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Enemy.png");
        mSr.sortingOrder = 5;
        monster.AddComponent<Rigidbody2D>().freezeRotation = true;
        var mCol = monster.AddComponent<BoxCollider2D>();
        mCol.size = new Vector2(1.0f, 1.45f);
        monster.AddComponent(monsterType);

        GameObject monsterPrefab = PrefabUtility.SaveAsPrefabAsset(monster, "Assets/Prefabs/Monster_2DSprite.prefab");
        DestroyImmediate(monster);

        float[] xs = { 3.0f, 8.0f, 13.0f };
        for (int i = 0; i < xs.Length; i++)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(monsterPrefab);
            inst.name = $"Monster_{i + 1}";
            inst.transform.position = new Vector3(xs[i], 0f, 0f);
        }

        string scenePath = "Assets/Scenes/SideView2DSpriteCombat.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "생성 완료",
            "Unity 6 New Input System + 2D Sprite Locomotion Blend Tree + 상체/팔 AvatarMask 공격 시스템 생성이 완료되었습니다!\nPlay 버튼을 눌러 바로 테스트하세요.",
            "확인");
    }

    private static GameObject Create2DSpritePlayerHierarchy(AnimatorController controller, Type playerCtrlType)
    {
        Sprite bodySp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Body.png");
        Sprite headSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Head.png");
        Sprite limbSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Limb.png");
        Sprite swordSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sprite_Sword.png");

        GameObject root = new GameObject("Player_2DSprite");
        var rb = root.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        var col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.85f, 2.0f);

        var anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        GameObject body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        var bodySr = body.AddComponent<SpriteRenderer>();
        bodySr.sprite = bodySp;
        bodySr.sortingOrder = 10;

        GameObject head = new GameObject("Head");
        head.transform.SetParent(body.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        var headSr = head.AddComponent<SpriteRenderer>();
        headSr.sprite = headSp;
        headSr.sortingOrder = 11;

        GameObject rightArmPivot = new GameObject("RightArmPivot");
        rightArmPivot.transform.SetParent(body.transform, false);
        rightArmPivot.transform.localPosition = new Vector3(0.15f, 0.42f, 0f);

        GameObject rightArm = new GameObject("RightArmSprite");
        rightArm.transform.SetParent(rightArmPivot.transform, false);
        rightArm.transform.localPosition = new Vector3(0f, -0.32f, 0f);
        rightArm.transform.localScale = new Vector3(0.65f, 0.75f, 1f);
        var rArmSr = rightArm.AddComponent<SpriteRenderer>();
        rArmSr.sprite = limbSp;
        rArmSr.sortingOrder = 15;

        GameObject sword = new GameObject("SwordSprite");
        sword.transform.SetParent(rightArmPivot.transform, false);
        sword.transform.localPosition = new Vector3(0.65f, -0.55f, 0f);
        var swordSr = sword.AddComponent<SpriteRenderer>();
        swordSr.sprite = swordSp;
        swordSr.sortingOrder = 16;

        GameObject leftArmPivot = new GameObject("LeftArmPivot");
        leftArmPivot.transform.SetParent(body.transform, false);
        leftArmPivot.transform.localPosition = new Vector3(-0.15f, 0.42f, 0f);

        GameObject leftArm = new GameObject("LeftArmSprite");
        leftArm.transform.SetParent(leftArmPivot.transform, false);
        leftArm.transform.localPosition = new Vector3(0f, -0.32f, 0f);
        leftArm.transform.localScale = new Vector3(0.65f, 0.75f, 1f);
        var lArmSr = leftArm.AddComponent<SpriteRenderer>();
        lArmSr.sprite = limbSp;
        lArmSr.sortingOrder = 6;

        GameObject leftLegPivot = new GameObject("LeftLegPivot");
        leftLegPivot.transform.SetParent(root.transform, false);
        leftLegPivot.transform.localPosition = new Vector3(-0.16f, -0.35f, 0f);

        GameObject leftLeg = new GameObject("LeftLegSprite");
        leftLeg.transform.SetParent(leftLegPivot.transform, false);
        leftLeg.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        leftLeg.transform.localScale = new Vector3(0.75f, 0.85f, 1f);
        var lLegSr = leftLeg.AddComponent<SpriteRenderer>();
        lLegSr.sprite = limbSp;
        lLegSr.sortingOrder = 7;

        GameObject rightLegPivot = new GameObject("RightLegPivot");
        rightLegPivot.transform.SetParent(root.transform, false);
        rightLegPivot.transform.localPosition = new Vector3(0.16f, -0.35f, 0f);

        GameObject rightLeg = new GameObject("RightLegSprite");
        rightLeg.transform.SetParent(rightLegPivot.transform, false);
        rightLeg.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        rightLeg.transform.localScale = new Vector3(0.75f, 0.85f, 1f);
        var rLegSr = rightLeg.AddComponent<SpriteRenderer>();
        rLegSr.sprite = limbSp;
        rLegSr.sortingOrder = 9;

        Component ctrl = root.AddComponent(playerCtrlType);
        SetField(ctrl, "animator", anim);

        return root;
    }

    private static AnimationClip CreateIdleClip(string path)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AnimationCurve bodyY = new AnimationCurve(
            new Keyframe(0f, 0.10f),
            new Keyframe(0.5f, 0.14f),
            new Keyframe(1.0f, 0.10f)
        );
        clip.SetCurve("Body", typeof(Transform), "localPosition.y", bodyY);
        clip.SetCurve("Body", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, 1f, 0f));
        clip.SetCurve("Body", typeof(Transform), "localPosition.z", AnimationCurve.Constant(0f, 1f, 0f));

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimationClip CreateLocomotionClip(string path, float freqMult, float swingAngle, float bobHeight)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        float dur = 0.8f / freqMult;
        float half = dur * 0.5f;

        AnimationCurve bodyY = new AnimationCurve(
            new Keyframe(0f, 0.10f),
            new Keyframe(half * 0.5f, 0.10f + bobHeight),
            new Keyframe(half, 0.10f),
            new Keyframe(half * 1.5f, 0.10f + bobHeight),
            new Keyframe(dur, 0.10f)
        );
        clip.SetCurve("Body", typeof(Transform), "localPosition.y", bodyY);
        clip.SetCurve("Body", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, dur, 0f));
        clip.SetCurve("Body", typeof(Transform), "localPosition.z", AnimationCurve.Constant(0f, dur, 0f));

        SetZRotationCurve(clip, "LeftLegPivot", dur, swingAngle, -swingAngle);
        SetZRotationCurve(clip, "RightLegPivot", dur, -swingAngle, swingAngle);

        SetZRotationCurve(clip, "LeftArmPivot", dur, -swingAngle * 0.7f, swingAngle * 0.7f);
        SetZRotationCurve(clip, "RightArmPivot", dur, swingAngle * 0.7f, -swingAngle * 0.7f);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimationClip CreateUpperBodyAttackClip(string path)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        float dur = 0.35f;

        AnimationCurve rotZ = new AnimationCurve(
            new Keyframe(0f, 45f),
            new Keyframe(0.12f, 95f),
            new Keyframe(0.24f, -75f),
            new Keyframe(dur, 0f)
        );
        clip.SetCurve("Body/RightArmPivot", typeof(Transform), "localEulerAnglesRaw.z", rotZ);
        clip.SetCurve("Body/RightArmPivot", typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, dur, 0f));
        clip.SetCurve("Body/RightArmPivot", typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, dur, 0f));

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimationClip CreateHitClip(string path)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        float dur = 0.25f;

        AnimationCurve bodyRot = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.1f, 22f),
            new Keyframe(dur, 0f)
        );
        clip.SetCurve("Body", typeof(Transform), "localEulerAnglesRaw.z", bodyRot);
        clip.SetCurve("Body", typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, dur, 0f));
        clip.SetCurve("Body", typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, dur, 0f));

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimationClip CreateDeathClip(string path)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        float dur = 0.45f;

        AnimationCurve rootRot = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(dur, 90f)
        );
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", rootRot);
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, dur, 0f));
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, dur, 0f));

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void SetZRotationCurve(AnimationClip clip, string relativePath, float dur, float startDeg, float midDeg)
    {
        float half = dur * 0.5f;
        AnimationCurve zCurve = new AnimationCurve(
            new Keyframe(0f, startDeg),
            new Keyframe(half, midDeg),
            new Keyframe(dur, startDeg)
        );
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.z", zCurve);
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, dur, 0f));
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, dur, 0f));
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing != -1) return existing;

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return 0;
    }
}
#endif
