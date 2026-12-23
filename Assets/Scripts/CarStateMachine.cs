using System;
using UnityEngine;

public enum CarState { Stopped, Normal, Drifting, Boosting, Reverse, Paradox }

/// <summary>
/// Конечный автомат (FSM) для управления состояниями автомобиля.
/// </summary>
public class CarStateMachine
{
    public CarState CurrentState { get; private set; }
    
    // Событие для оповещения других систем (например, Drive.cs)
    public event Action<CarState, CarState> OnStateChanged; 

    public CarStateMachine(CarState startState = CarState.Stopped)
    {
        CurrentState = startState;
    }

    /// <summary>
    /// Попытка перехода в новое состояние.
    /// </summary>
    public void ChangeState(CarState newState)
    {
        if (CurrentState == newState) return;

        // Защита от некорректных переходов (например, из Буста сразу в Задний ход)
        if (!IsValidTransition(CurrentState, newState)) return;

        ExitState(CurrentState);  // Вызов логики выхода
        CarState oldState = CurrentState;
        CurrentState = newState;  // Смена состояния
        EnterState(newState);     // Вызов логики входа

        OnStateChanged?.Invoke(oldState, CurrentState);
    }

    /// <summary>
    /// Правила, какие переходы разрешены.
    /// </summary>
        private bool IsValidTransition(CarState from, CarState to)
    {
        if (from == CarState.Paradox) return false;
        if (to == CarState.Stopped) return true;

        switch (from)
        {
            case CarState.Stopped:
                return to == CarState.Normal || to == CarState.Reverse;
            case CarState.Reverse:
                // ДОБАВЛЕНО: to == CarState.Drifting (теперь можно дрифтовать задом)
                return to == CarState.Normal || to == CarState.Stopped || to == CarState.Drifting;
            case CarState.Normal:
                return to == CarState.Drifting || to == CarState.Boosting || to == CarState.Reverse;
            case CarState.Drifting:
                return to == CarState.Normal || to == CarState.Boosting;
            case CarState.Boosting:
                return to == CarState.Normal || to == CarState.Drifting;
            default:
                return false;
        }
    }

    /// <summary>
    /// Логика, которая выполняется при входе в состояние.
    /// </summary>
    private void EnterState(CarState state)
    {
        switch (state)
        {
            case CarState.Drifting:
                Debug.Log("[FSM] in drift");
                break;
            case CarState.Boosting:
                Debug.Log("[FSM] in boost");
                break;
            case CarState.Reverse:
                Debug.Log("[FSM] in reverse");
                break;
        }
    }

    /// <summary>
    /// Логика, которая выполняется при выходе из состояния.
    /// </summary>
    private void ExitState(CarState state)
    {
        switch (state)
        {
            case CarState.Drifting:
                Debug.Log("[FSM] out of drift");
                break;
            case CarState.Boosting:
                Debug.Log("[FSM] out of boost");
                break;
        }
    }
}