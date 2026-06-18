using UnityEngine;

public class Worker : Character
{
    [Header("Worker Specific")]
    public float harvestTime = 2f;
    public int carryCapacity = 10;

    private Plant currentPlantTarget;
    private Customer currentCustomerTarget;
    private int currentCarryingAmount = 0;
    private float actionTimer = 0f;

    protected override void HandleState()
    {
        switch (currentState)
        {
            case CharacterState.Moving:
                if (agent.remainingDistance <= agent.stoppingDistance + 0.2f)
                {
                    OnArrivedAtDestination();
                }
                break;

            case CharacterState.Working:
                HandleHarvesting();
                break;

            case CharacterState.Delivering:
                HandleDelivering();
                break;
        }
    }

    private void OnArrivedAtDestination()
    {
        if (currentPlantTarget != null)
        {
            currentState = CharacterState.Working;
            actionTimer = harvestTime / GetStatMultiplier(StatType.HarvestSpeed);
        }
        else if (currentCustomerTarget != null)
        {
            currentState = CharacterState.Delivering;
        }
    }

    private void HandleHarvesting()
    {
        actionTimer -= Time.deltaTime;
        if (actionTimer <= 0)
        {
            if (currentPlantTarget != null && currentPlantTarget.Harvest(this))
            {
                currentCarryingAmount = Mathf.Min(carryCapacity, currentPlantTarget.currentStock);
                currentPlantTarget = null;

                // Tìm Customer để giao hàng
                //WorkerManager.Instance.AssignDeliveryTask(this);
            }
        }
    }

    private void HandleDelivering()
    {
        if (currentCustomerTarget != null)
        {
            //bool success = currentCustomerTarget.ReceiveFruits(this, currentCarryingAmount);
            //if (success)
            //{
            //    currentCarryingAmount = 0;
            //    currentCustomerTarget = null;
            //    //WorkerManager.Instance.AssignIdleTask(this);
            //}
        }
    }

    //Public API
    public void AssignHarvestTask(Plant plant)
    {
        currentPlantTarget = plant;
        currentCustomerTarget = null;
        MoveTo(plant.transform.position);
    }

    public void AssignDeliveryTask(Customer customer)
    {
        currentCustomerTarget = customer;
        currentPlantTarget = null;
        MoveTo(customer.transform.position);
    }

    public int GetCarryingAmount() => currentCarryingAmount;
}