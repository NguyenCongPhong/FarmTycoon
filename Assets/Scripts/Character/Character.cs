using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System;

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
    private float moveSpeed = 1000f;
    private float rotationSpeed = 8f;
    [Tooltip("Khoảng cách dừng lại trước mục tiêu (NavMeshAgent.stoppingDistance)")]
    private float stoppingDistance = 10f;

    [Header("References")]
    public Animator animator;
    public NavMeshAgent agent;

    protected CharacterState currentState = CharacterState.Idle;
    protected Transform targetTransform;

    // Buff System
    protected List<CharacterBuff> activeBuffs = new List<CharacterBuff>();

    private static readonly int AnimIsMoving = Animator.StringToHash("IsCarryMove");

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        agent.speed = moveSpeed * GetStatMultiplier(StatType.MoveSpeed);
        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;
    }

    protected virtual void Update()
    {
        UpdateAnimation();
        HandleState();
        TickBuffs();
    }

    protected abstract void HandleState();

    protected virtual void UpdateAnimation()
    {
        if (animator == null) return;

        bool isMoving = agent.velocity.magnitude > 0.1f;
        animator.SetBool(AnimIsMoving, isMoving);
    }

    /// <summary>
    /// Di chuyển character đến điểm đích trên NavMesh.
    /// Tự động tìm đường, tránh chướng ngại vật, vượt obstacle nhờ NavMeshAgent.
    /// </summary>
    public virtual void MoveTo(Vector3 destination)
    {
        if (agent == null) return;

        // Đảm bảo agent đang trên NavMesh trước khi set destination,
        // tránh exception khi gọi từ vị trí spawn không hợp lệ.
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                return;
        }

        agent.isStopped = false;
        agent.SetDestination(destination);
        currentState = CharacterState.Moving;
    }

    public void StopMoving()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        currentState = CharacterState.Idle;
    }

    // ───────────────────────── Buff System ─────────────────────────
    public void AddBuff(CharacterBuff buff)
    {
        activeBuffs.Add(buff);
        buff.Apply(this);
        RefreshMoveSpeed();
    }

    public void RemoveBuff(CharacterBuff buff)
    {
        activeBuffs.Remove(buff);
        buff.Remove(this);
        RefreshMoveSpeed();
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

    private void RefreshMoveSpeed()
    {
        if (agent != null)
            agent.speed = moveSpeed * GetStatMultiplier(StatType.MoveSpeed);
    }

    private void TickBuffs()
    {
        // Buff hết hạn được dọn dẹp tại đây (duration > 0)
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            activeBuffs[i].Tick(Time.deltaTime);
            if (activeBuffs[i].IsExpired)
            {
                RemoveBuff(activeBuffs[i]);
            }
        }
    }

    public CharacterState GetCurrentState() => currentState;
}