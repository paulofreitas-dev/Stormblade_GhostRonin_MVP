using UnityEngine;
using System.Collections;

public class EnemyDeathController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health health;
    [SerializeField] private EnemyMovement movement;
    [SerializeField] private EnemyCombat combat;
    [SerializeField] private EnemyAnimationController animationController;
    [SerializeField] private OniSoldierBrain brain;
    [SerializeField] private EnemyDespawnController despawnController;
    [SerializeField] private Collider2D hurtboxCollider;
    [SerializeField] private EnemyRewardDrop rewardDrop;
    [SerializeField] private EnemyFacingController facingController;
    [SerializeField] private EnemyLaneMovement laneMovement;

    [Header("Fatal Pushback")]
    [SerializeField, Min(0f)] private float fatalPushbackSpeed = 3.5f;
    [SerializeField, Min(0f)] private float fatalPushbackDuration = 0.12f;

    private float fatalPushDirection;

    [Header("Runtime Debug")]
    [SerializeField] private bool isDying;

    public bool IsDying => isDying;

    private void Awake()
    {
        if(health == null)
            health = GetComponent<Health>();

        if(movement == null)
            movement = GetComponent<EnemyMovement>();

        if(combat == null)
            combat = GetComponent<EnemyCombat>();

        if(animationController == null)
            animationController = GetComponent<EnemyAnimationController>();

        if(brain == null)
            brain = GetComponent<OniSoldierBrain>();

        if(despawnController == null)
            despawnController = GetComponent<EnemyDespawnController>();

        if(rewardDrop == null)
            rewardDrop = GetComponent<EnemyRewardDrop>();

        if(facingController == null)
            facingController = GetComponent<EnemyFacingController>();

        if(laneMovement == null)
            laneMovement = GetComponent<EnemyLaneMovement>();
    }

    private void OnEnable()
    {
        if(health != null)
        {
            health.OnDamaged += CaptureFatalDamage;
            health.OnDied += HandleDeath;
        }
    }

    private void OnDisable()
    {
        if(health != null)
        {
            health.OnDamaged -= CaptureFatalDamage;
            health.OnDied -= HandleDeath;
        }
    }

    private void CaptureFatalDamage(DamageData damageData)
    {
        // Captura apenas golpes que causaram morte
        if(health == null || !health.IsDead)
            return;

        fatalPushDirection = EnemyDamageDirectionUtility.CalculatePushDirection(transform, damageData.sourceTransform, facingController);

        // O Oni olha para a origem do golpe fatal
        if(facingController != null && damageData.sourceTransform != null)
        {
            float directionToAttacker = damageData.sourceTransform.position.x - transform.position.x;

            if(Mathf.Abs(directionToAttacker) > 0.01f)
                facingController.SetFacing(directionToAttacker);
        }
    }

    private void HandleDeath()
    {
        if(isDying)
            return;
        
        isDying = true;

        // A IA para imediatamente
        if(brain != null)
            brain.enabled = false;

        // Interrompe avanço e qualquer pushback anterior
        if(movement != null)
        {
            movement.SetMovementEnabled(false);
            movement.Stop();
        }

        // Bloqueia ataques e dano de contato
        if(combat != null)
            combat.DisableAllDamage();

        // Preserva o fluxo existente de morte
        if(despawnController != null)
            despawnController.enabled = false;

        if(hurtboxCollider != null)
            hurtboxCollider.enabled = false;

        // Interrompe a animação de movimento
        if(animationController != null)
            animationController.PlayDeath();

        // Executa recuo antes de iniciar Death
        StartCoroutine(PlayDeathWithFatalPushback());

        Debug.Log($"[ENEMY DEATH] {name} iniciou morte.", this);
    }

    private IEnumerator PlayDeathWithFatalPushback()
    {
        // Evita conflito com o movimento físico de troca de lane
        while(laneMovement != null && laneMovement.isActiveAndEnabled && laneMovement.IsMovingBetweenLanes)
            yield return new WaitForFixedUpdate();

        // Inicia o pushback físico
        if(movement != null && movement.isActiveAndEnabled && Mathf.Abs(fatalPushDirection) > 0.01f)
            movement.StartDamagePushback(fatalPushDirection, fatalPushbackSpeed, fatalPushbackDuration);
        
        // Inicia o Death sem aguardar o fim do pushback
        if(animationController != null)
            animationController.PlayDeath();
    }

    public void AnimationEvent_DeathFinished()
    {
        if(!isDying)
            return;

        if(rewardDrop != null)
            rewardDrop.SpawnReward();

        Debug.Log($"[ENEMY DEATH] {name} finalizou morte.", this);

        Destroy(gameObject);
    }
}
