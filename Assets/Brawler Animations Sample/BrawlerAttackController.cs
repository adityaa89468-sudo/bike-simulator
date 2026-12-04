using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class BrawlerAttackController : MonoBehaviour
{
    private enum WeaponType
    {
        Fist,
        Gun1,
        Gun2,
        Sword
    }

    [SerializeField] private AnimationClip fistAttackClip;
    [SerializeField] private AnimationClip legAttackClip;
    [SerializeField] private UnityEngine.UI.Button fistAttackButton;
    [SerializeField] private UnityEngine.UI.Button legAttackButton;
    [SerializeField] private UnityEngine.UI.Button weaponSelectorButton;
    [SerializeField] private GameObject weaponOptionsPanel;
    [SerializeField] private UnityEngine.UI.Button fistOptionButton;
    [SerializeField] private UnityEngine.UI.Button gun1OptionButton;
    [SerializeField] private UnityEngine.UI.Button gun2OptionButton;
    [SerializeField] private UnityEngine.UI.Button swordOptionButton;
    [SerializeField] private UnityEngine.UI.Text weaponSelectorLabel;
    [SerializeField] private GameObject swordObject;

    private Animator animator;
    private StarterAssets.ThirdPersonController movementController;
    private StarterAssets.StarterAssetsInputs starterAssetsInputs;
    private PlayableGraph attackGraph;
    private Coroutine attackRoutine;
    private bool movementControllerWasEnabled;
    private bool movementLocked;
    private WeaponType selectedWeapon = WeaponType.Fist;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("Brawler attacks require an Animator on the same GameObject.", this);
            enabled = false;
            return;
        }

        movementController = GetComponent<StarterAssets.ThirdPersonController>();
        starterAssetsInputs = GetComponent<StarterAssets.StarterAssetsInputs>();
        if (movementController == null || starterAssetsInputs == null)
        {
            Debug.LogError("Brawler attacks require the Starter Assets controller and inputs.", this);
            enabled = false;
        }

        RefreshWeaponUI();
    }

    private void OnEnable()
    {
        if (fistAttackButton != null)
            fistAttackButton.onClick.AddListener(PlayFistAttack);
        if (legAttackButton != null)
            legAttackButton.onClick.AddListener(PlayLegAttack);
        if (weaponSelectorButton != null)
            weaponSelectorButton.onClick.AddListener(ToggleWeaponOptions);
        if (fistOptionButton != null)
            fistOptionButton.onClick.AddListener(SelectFist);
        if (gun1OptionButton != null)
            gun1OptionButton.onClick.AddListener(SelectGun1);
        if (gun2OptionButton != null)
            gun2OptionButton.onClick.AddListener(SelectGun2);
        if (swordOptionButton != null)
            swordOptionButton.onClick.AddListener(SelectSword);
    }

    private void OnDisable()
    {
        if (fistAttackButton != null)
            fistAttackButton.onClick.RemoveListener(PlayFistAttack);
        if (legAttackButton != null)
            legAttackButton.onClick.RemoveListener(PlayLegAttack);
        if (weaponSelectorButton != null)
            weaponSelectorButton.onClick.RemoveListener(ToggleWeaponOptions);
        if (fistOptionButton != null)
            fistOptionButton.onClick.RemoveListener(SelectFist);
        if (gun1OptionButton != null)
            gun1OptionButton.onClick.RemoveListener(SelectGun1);
        if (gun2OptionButton != null)
            gun2OptionButton.onClick.RemoveListener(SelectGun2);
        if (swordOptionButton != null)
            swordOptionButton.onClick.RemoveListener(SelectSword);

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (attackGraph.IsValid())
            attackGraph.Destroy();

        RestoreMovement();
    }

    private void ToggleWeaponOptions()
    {
        if (weaponOptionsPanel != null)
            weaponOptionsPanel.SetActive(!weaponOptionsPanel.activeSelf);
    }

    private void SelectFist()
    {
        SelectWeapon(WeaponType.Fist);
    }

    private void SelectGun1()
    {
        SelectWeapon(WeaponType.Gun1);
    }

    private void SelectGun2()
    {
        SelectWeapon(WeaponType.Gun2);
    }

    private void SelectSword()
    {
        SelectWeapon(WeaponType.Sword);
    }

    private void SelectWeapon(WeaponType weapon)
    {
        selectedWeapon = weapon;
        if (weaponOptionsPanel != null)
            weaponOptionsPanel.SetActive(false);
        RefreshWeaponUI();
    }

    private void RefreshWeaponUI()
    {
        var attacksAvailable = selectedWeapon == WeaponType.Fist;
        if (weaponSelectorLabel != null)
        {
            var weaponName = selectedWeapon == WeaponType.Gun1 ? "GUN 1" :
                selectedWeapon == WeaponType.Gun2 ? "GUN 2" :
                selectedWeapon.ToString().ToUpperInvariant();
            weaponSelectorLabel.text = "WEAPON: " + weaponName +
                (attacksAvailable ? "  v" : " (SOON)  v");
        }

        if (fistAttackButton != null)
            fistAttackButton.interactable = attacksAvailable;
        if (legAttackButton != null)
            legAttackButton.interactable = attacksAvailable;
        if (swordObject != null)
            swordObject.SetActive(selectedWeapon == WeaponType.Sword);
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                SelectGun1();
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                SelectGun2();
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                SelectSword();
            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
                SelectFist();
            if (keyboard.leftBracketKey.wasPressedThisFrame)
                PlayFistAttack();
            if (keyboard.rightBracketKey.wasPressedThisFrame)
                PlayLegAttack();
        }
#else
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            SelectGun1();
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            SelectGun2();
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            SelectSword();
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            SelectFist();
        if (Input.GetKeyDown(KeyCode.LeftBracket))
            PlayFistAttack();
        if (Input.GetKeyDown(KeyCode.RightBracket))
            PlayLegAttack();
#endif
    }

    public void PlayFistAttack()
    {
        PlayAttack(fistAttackClip);
    }

    public void PlayLegAttack()
    {
        PlayAttack(legAttackClip);
    }

    private void PlayAttack(AnimationClip clip)
    {
        if (selectedWeapon != WeaponType.Fist)
            return;

        if (clip == null)
        {
            Debug.LogError("An attack AnimationClip is not assigned.", this);
            return;
        }

        if (!movementController.Grounded ||
            starterAssetsInputs.jump ||
            animator.GetBool("Jump") ||
            animator.GetBool("FreeFall"))
        {
            return;
        }

        if (!movementLocked)
        {
            movementControllerWasEnabled = movementController.enabled;
            movementController.enabled = false;
            movementLocked = true;
        }

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (attackGraph.IsValid())
            attackGraph.Destroy();

        attackGraph = PlayableGraph.Create("BrawlerAttack");
        var output = AnimationPlayableOutput.Create(attackGraph, "Attack", animator);
        var playable = AnimationClipPlayable.Create(attackGraph, clip);
        playable.SetApplyFootIK(true);
        playable.SetApplyPlayableIK(true);
        output.SetSourcePlayable(playable);
        attackGraph.Play();

        attackRoutine = StartCoroutine(StopAttackAfter(clip.length));
    }

    private IEnumerator StopAttackAfter(float duration)
    {
        yield return new WaitForSeconds(duration);

        if (attackGraph.IsValid())
            attackGraph.Destroy();
        attackRoutine = null;
        RestoreMovement();
    }

    private void RestoreMovement()
    {
        if (!movementLocked)
            return;

        if (movementController != null)
            movementController.enabled = movementControllerWasEnabled;

        movementLocked = false;
    }
}
