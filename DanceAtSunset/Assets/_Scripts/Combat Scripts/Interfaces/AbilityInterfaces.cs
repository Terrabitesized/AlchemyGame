using System;
using System.Collections;
using System.Collections.Generic;
using Alchemy.Inspector;
using NUnit.Framework;
using Unity.Hierarchy;
using UnityEngine;

// GENERAL STRUCTURE:
/**
 * All things in the game with health should implement IDamagable. Each 'skill' in the game
 * is an Ability, which contains a list of specific effects. An ability can have multiple effects,
 * and applies all of them to a given IDamagable target based on a chosen targeting strategy.
 * 
 * In essence -> Abilities are created, which have a list of effects. Then, when an ability is used,
 * the ability determines who to target based on its pre-determined targeting strategy. Once a target
 * that implements IDamagable is found, it then calls Ability.Execute(), which calls Effect.Apply()
 * for each effect on the given ability.
 * 
 * https://www.youtube.com/watch?v=aZanRrhBg-8
 */

public enum DamageType { Typeless, Astra, Revol, Vertis };

[Serializable]
public class Ability
{
    [Header("Effects")]
    [SerializeReference] public List<IEffectFactory<IDamagable>> effects = new();

    [Header("Targeting")]
    [SerializeReference] public TargetingStrategy targetingStrategy;

    [Header("Casting Properties")]
    [SerializeReference] public bool requiresCasting;
    [ShowIf(nameof(requiresCasting))] public float castDuration;

    [SerializeReference] public Ability followUpAbility = null;
    private bool hasCompleted = false;

    public void Target(TargetingManager targetingManager, IDamagable attacker)
    {
        if(targetingStrategy != null)
            targetingStrategy.Start(this, targetingManager, attacker);
    }

    public void Execute(IDamagable target, IDamagable attacker)
    {
        foreach (var effect in effects)
        {
            var runtimeEffect = effect.Create();
            target.ApplyEffect(runtimeEffect, attacker);
        }
    }

    // Called after a given targeting strategy finishes, allowing for a single ability
    // to have multiple effects with different targeting strategies.
    public void AbilityCompletion(TargetingManager targetingManager, IDamagable attacker)
    {
        if (followUpAbility != null)
        {
            followUpAbility.Target(targetingManager, attacker);
        }
    }
}

public interface IDamagable
{
    Stats Stats { get; set; }
    public void TakeDamage(int basePower, Stats attackerStats);
    void ApplyEffect(IEffect<IDamagable> effect, IDamagable attacker);
}

public interface IEffectFactory<TTarget>
{
    IEffect<TTarget> Create();
}

public interface IEffect<TTarget>
{
    public string EffectName { get; set; }
    public Sprite EffectIcon { get; set; }

    void Apply(TTarget target, IDamagable attacker);
    void Cancel();
    event Action<IEffect<TTarget>> OnCompleted;
}

[Serializable]
public class DamageEffectFactory : IEffectFactory<IDamagable>
{
    [Header("Effect Display")]
    public string EffectName;
    public Sprite EffectIcon;

    [Header("Effect Paramters")]
    public int basePower = 10;
    public DamageType damageType = DamageType.Typeless;

    public IEffect<IDamagable> Create()
    {
        return new DamageEffect
        {
            EffectName = EffectName,
            EffectIcon = EffectIcon,
            basePower = basePower
        };
    }

}

/// <summary>
/// A single instance of damage to an enemy.
/// </summary>
[Serializable]
public struct DamageEffect : IEffect<IDamagable>
{
    public string EffectName { get; set; }
    public Sprite EffectIcon { get; set; }

    public int basePower;
    public DamageType damageType;

    public event Action<IEffect<IDamagable>> OnCompleted;

    public void Apply(IDamagable target, IDamagable attacker)
    {
        target.TakeDamage(basePower, attacker.Stats);
        OnCompleted?.Invoke(this);
    }

    public void Cancel()
    {
        OnCompleted?.Invoke(this);
    }
}

[Serializable]
public class StatModifyingEffectFactory : IEffectFactory<IDamagable>
{
    [Header("Effect Display")]
    public string EffectName;
    public Sprite EffectIcon;

    [Header("Effect Paramters")]
    public StatType statType = StatType.Attack;
    public OperatorType operatorType = OperatorType.Add;
    public float value = 5;
    public float duration = 10f;

    public IEffect<IDamagable> Create()
    {
        return new StatModifyingEffect
        {
            EffectName = EffectName,
            EffectIcon = EffectIcon,
            statType = statType,
            operatorType = operatorType,
            value = value,
            duration = duration
        };
    }

}

/// <summary>
/// Modifies a specified stat for a set duration using the given value and operation.
/// </summary>
[Serializable]
public struct StatModifyingEffect : IEffect<IDamagable>
{
    public string EffectName { get; set; }
    public Sprite EffectIcon { get; set; }

    public StatType statType;
    public OperatorType operatorType;
    public float value;
    public float duration;

    public event Action<IEffect<IDamagable>> OnCompleted;

    public void Apply(IDamagable target, IDamagable attacker)
    {
        float modifierValue = value;

        switch(operatorType)
        {
            case OperatorType.Add:
                target.Stats.Mediator.AddModifier(new BasicStatModifier(
                statType,
                duration,
                v => v + (int)modifierValue));
                break;
            case OperatorType.Multiply:
                target.Stats.Mediator.AddModifier(new BasicStatModifier(
                statType,
                duration,
                v => (int)(v * modifierValue)));
                break;
        }
        OnCompleted?.Invoke(this);
    }

    public void Cancel()
    {
        OnCompleted?.Invoke(this);
    }
}

public enum StatusEffect { Poison, Burn, Sleep, Confuse };
[Serializable]
public class DamageOverTimeEffectFactory : IEffectFactory<IDamagable>
{
    [Header("Effect Display")]
    public string EffectName;
    public Sprite EffectIcon;

    [Header("Effect Paramters")]
    public float duration = 5f;
    public float tickInterval = 1f;
    public int damagePerTick = 1;
    public StatusEffect statusEffect = StatusEffect.Poison;

    public IEffect<IDamagable> Create()
    {
        return new DamageOverTimeEffect
        { 
            EffectName = EffectName,
            EffectIcon = EffectIcon,
            duration = duration,
            tickInterval = tickInterval,
            damagePerTick = damagePerTick
        };

    }

}

/// <summary>
/// Applies damage over time instance to an enemy.
/// </summary>
[Serializable]
public struct DamageOverTimeEffect : IEffect<IDamagable>
{
    public string EffectName { get; set; }
    public Sprite EffectIcon { get; set; }

    public float duration;
    public float tickInterval;
    public int damagePerTick;
    public StatusEffect statusEffect;

    IDamagable target;
    IDamagable attacker;
    Coroutine damageCoroutine;

    public event Action<IEffect<IDamagable>> OnCompleted;

    public void Apply(IDamagable target, IDamagable attacker)
    {
        this.target = target;
        this.attacker = attacker;

        damageCoroutine = CoroutineRunner.Instance?.StartCoroutine(DamageTick());
    }

    public IEnumerator DamageTick()
    {
        for(float i = 0; i < duration; i += tickInterval)
        {
            yield return GameFlowUtility.WaitForGameplaySeconds(tickInterval);
            target?.TakeDamage(damagePerTick, null); // null for true damage
        }

        Cancel();
    }

    public void Cancel()
    {
        if (damageCoroutine != null)
        {
            CoroutineRunner.Instance?.StopCoroutine(damageCoroutine);
            damageCoroutine = null;
        }

        target = null;
        damageCoroutine = null;
        OnCompleted?.Invoke(this);
    }
}