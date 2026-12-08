using UnityEngine;

public static class EnemyDamageDirectionUtility
{
    public static float CalculatePushDirection(Transform target, Transform damageSource, EnemyFacingController facingController)
    {
        // Recuo na direção oposta a origem do dano
        if(target != null && damageSource != null)
        {
            float differenceX = target.position.x - damageSource.position.x;

            if(Mathf.Abs(differenceX) > 0.01f)
                return Mathf.Sign(differenceX);
        }

        // Fallback: direção oposta a orientação atual
        if(facingController != null)
            return facingController.CurrentDirection > 0f ? -1f : 1f;

        return 0f;
    }
}
