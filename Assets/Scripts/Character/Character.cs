using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public enum CharacterState
{
    Idle,
    Moving,
    Working,
    Delivering,
    Waiting,
    Leaving
}

[RequireComponent(typeof(NavMeshAgent))]
public abstract class Character : MonoBehaviour
{
    [Header("Base Character Stats")]
    public string characterName = "Worker";
    public float moveSpeed = 3.5f;
    public float rotationSpeed = 8f;

    [Header("References")]
    public Animator animator;
    public NavMeshAgent agent;

    protected CharacterState currentState = CharacterState.Idle;
    protected Transform targetTransform;

    // Buff System
    protected List<CharacterBuff> activeBuffs = new List<CharacterBuff>();

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        agent.speed = moveSpeed;
    }

    protected virtual void Update()
    {
        UpdateAnimation();
        HandleState();
    }

    protected abstract void HandleState();

    protected virtual void UpdateAnimation()
    {
        if (animator == null) return;

        bool isMoving = agent.velocity.magnitude > 0.1f;
        animator.SetBool("IsMoving", isMoving);
    }

    public virtual void MoveTo(Vector3 destination)
    {
        if (agent.isOnNavMesh)
        {
            agent.SetDestination(destination);
            currentState = CharacterState.Moving;
        }
    }

    public void StopMoving()
    {
        if (agent.isOnNavMesh)
            agent.ResetPath();
        currentState = CharacterState.Idle;
    }

    // Buff System
    public void AddBuff(CharacterBuff buff)
    {
        activeBuffs.Add(buff);
        buff.Apply(this);
    }

    public void RemoveBuff(CharacterBuff buff)
    {
        activeBuffs.Remove(buff);
        buff.Remove(this);
    }

    public float GetStatMultiplier(StatType statType)
    {
        float multiplier = 1f;
        foreach (var buff in activeBuffs)
        {
            multiplier *= buff.GetMultiplier(statType);
        }
        return multiplier;
    }

    public CharacterState GetCurrentState() => currentState;
}