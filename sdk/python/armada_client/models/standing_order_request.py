from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.standing_order_action_enum import StandingOrderActionEnum
from ..models.standing_order_schedule_enum import StandingOrderScheduleEnum
from ..models.standing_order_state_enum import StandingOrderStateEnum
from ..models.wake_catch_up_enum import WakeCatchUpEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StandingOrderRequest")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Title",
    "Objective",
    "Healthy",
    "MayDo",
    "EscalateTo",
    "Schedule",
    "MinIntervalMinutes",
    "MaxIntervalMinutes",
    "CronExpression",
    "TimeZone",
    "Action",
    "VesselId",
    "Pipeline",
    "WorkEmployee",
    "WorkDuty",
    "Instructions",
    "CatchUp",
    "State",
    "Reason",
)


@_attrs_define
class StandingOrderRequest:
    """
    Attributes:
        employee_id (None | str | Unset):
        title (None | str | Unset):
        objective (None | str | Unset):
        healthy (None | str | Unset):
        may_do (None | str | Unset):
        escalate_to (None | str | Unset):
        schedule (None | StandingOrderScheduleEnum | Unset):
        min_interval_minutes (int | None | Unset):
        max_interval_minutes (int | None | Unset):
        cron_expression (None | str | Unset):
        time_zone (None | str | Unset):
        action (None | StandingOrderActionEnum | Unset):
        vessel_id (None | str | Unset):
        pipeline (None | str | Unset):
        work_employee (None | str | Unset):
        work_duty (DutyEnum | None | Unset):
        instructions (None | str | Unset):
        catch_up (None | Unset | WakeCatchUpEnum):
        state (None | StandingOrderStateEnum | Unset):
        reason (None | str | Unset):
    """

    employee_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    objective: None | str | Unset = UNSET
    healthy: None | str | Unset = UNSET
    may_do: None | str | Unset = UNSET
    escalate_to: None | str | Unset = UNSET
    schedule: None | StandingOrderScheduleEnum | Unset = UNSET
    min_interval_minutes: int | None | Unset = UNSET
    max_interval_minutes: int | None | Unset = UNSET
    cron_expression: None | str | Unset = UNSET
    time_zone: None | str | Unset = UNSET
    action: None | StandingOrderActionEnum | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    work_employee: None | str | Unset = UNSET
    work_duty: DutyEnum | None | Unset = UNSET
    instructions: None | str | Unset = UNSET
    catch_up: None | Unset | WakeCatchUpEnum = UNSET
    state: None | StandingOrderStateEnum | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        objective: None | str | Unset
        if isinstance(self.objective, Unset):
            objective = UNSET
        else:
            objective = self.objective

        healthy: None | str | Unset
        if isinstance(self.healthy, Unset):
            healthy = UNSET
        else:
            healthy = self.healthy

        may_do: None | str | Unset
        if isinstance(self.may_do, Unset):
            may_do = UNSET
        else:
            may_do = self.may_do

        escalate_to: None | str | Unset
        if isinstance(self.escalate_to, Unset):
            escalate_to = UNSET
        else:
            escalate_to = self.escalate_to

        schedule: None | str | Unset
        if isinstance(self.schedule, Unset):
            schedule = UNSET
        elif isinstance(self.schedule, StandingOrderScheduleEnum):
            schedule = self.schedule.value
        else:
            schedule = self.schedule

        min_interval_minutes: int | None | Unset
        if isinstance(self.min_interval_minutes, Unset):
            min_interval_minutes = UNSET
        else:
            min_interval_minutes = self.min_interval_minutes

        max_interval_minutes: int | None | Unset
        if isinstance(self.max_interval_minutes, Unset):
            max_interval_minutes = UNSET
        else:
            max_interval_minutes = self.max_interval_minutes

        cron_expression: None | str | Unset
        if isinstance(self.cron_expression, Unset):
            cron_expression = UNSET
        else:
            cron_expression = self.cron_expression

        time_zone: None | str | Unset
        if isinstance(self.time_zone, Unset):
            time_zone = UNSET
        else:
            time_zone = self.time_zone

        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, StandingOrderActionEnum):
            action = self.action.value
        else:
            action = self.action

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        pipeline: None | str | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        else:
            pipeline = self.pipeline

        work_employee: None | str | Unset
        if isinstance(self.work_employee, Unset):
            work_employee = UNSET
        else:
            work_employee = self.work_employee

        work_duty: None | str | Unset
        if isinstance(self.work_duty, Unset):
            work_duty = UNSET
        elif isinstance(self.work_duty, DutyEnum):
            work_duty = self.work_duty.value
        else:
            work_duty = self.work_duty

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        catch_up: None | str | Unset
        if isinstance(self.catch_up, Unset):
            catch_up = UNSET
        elif isinstance(self.catch_up, WakeCatchUpEnum):
            catch_up = self.catch_up.value
        else:
            catch_up = self.catch_up

        state: None | str | Unset
        if isinstance(self.state, Unset):
            state = UNSET
        elif isinstance(self.state, StandingOrderStateEnum):
            state = self.state.value
        else:
            state = self.state

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if title is not UNSET:
            field_dict["Title"] = title
        if objective is not UNSET:
            field_dict["Objective"] = objective
        if healthy is not UNSET:
            field_dict["Healthy"] = healthy
        if may_do is not UNSET:
            field_dict["MayDo"] = may_do
        if escalate_to is not UNSET:
            field_dict["EscalateTo"] = escalate_to
        if schedule is not UNSET:
            field_dict["Schedule"] = schedule
        if min_interval_minutes is not UNSET:
            field_dict["MinIntervalMinutes"] = min_interval_minutes
        if max_interval_minutes is not UNSET:
            field_dict["MaxIntervalMinutes"] = max_interval_minutes
        if cron_expression is not UNSET:
            field_dict["CronExpression"] = cron_expression
        if time_zone is not UNSET:
            field_dict["TimeZone"] = time_zone
        if action is not UNSET:
            field_dict["Action"] = action
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if work_employee is not UNSET:
            field_dict["WorkEmployee"] = work_employee
        if work_duty is not UNSET:
            field_dict["WorkDuty"] = work_duty
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if catch_up is not UNSET:
            field_dict["CatchUp"] = catch_up
        if state is not UNSET:
            field_dict["State"] = state
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_objective(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective = _parse_objective(d.pop("Objective", UNSET))

        def _parse_healthy(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        healthy = _parse_healthy(d.pop("Healthy", UNSET))

        def _parse_may_do(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        may_do = _parse_may_do(d.pop("MayDo", UNSET))

        def _parse_escalate_to(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        escalate_to = _parse_escalate_to(d.pop("EscalateTo", UNSET))

        def _parse_schedule(data: object) -> None | StandingOrderScheduleEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                schedule_type_0 = StandingOrderScheduleEnum(data)

                return schedule_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingOrderScheduleEnum | Unset, data)

        schedule = _parse_schedule(d.pop("Schedule", UNSET))

        def _parse_min_interval_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        min_interval_minutes = _parse_min_interval_minutes(d.pop("MinIntervalMinutes", UNSET))

        def _parse_max_interval_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_interval_minutes = _parse_max_interval_minutes(d.pop("MaxIntervalMinutes", UNSET))

        def _parse_cron_expression(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cron_expression = _parse_cron_expression(d.pop("CronExpression", UNSET))

        def _parse_time_zone(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        time_zone = _parse_time_zone(d.pop("TimeZone", UNSET))

        def _parse_action(data: object) -> None | StandingOrderActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                action_type_0 = StandingOrderActionEnum(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingOrderActionEnum | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_pipeline(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        def _parse_work_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        work_employee = _parse_work_employee(d.pop("WorkEmployee", UNSET))

        def _parse_work_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                work_duty_type_0 = DutyEnum(data)

                return work_duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        work_duty = _parse_work_duty(d.pop("WorkDuty", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_catch_up(data: object) -> None | Unset | WakeCatchUpEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                catch_up_type_0 = WakeCatchUpEnum(data)

                return catch_up_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WakeCatchUpEnum, data)

        catch_up = _parse_catch_up(d.pop("CatchUp", UNSET))

        def _parse_state(data: object) -> None | StandingOrderStateEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                state_type_0 = StandingOrderStateEnum(data)

                return state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingOrderStateEnum | Unset, data)

        state = _parse_state(d.pop("State", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        standing_order_request = cls(
            employee_id=employee_id,
            title=title,
            objective=objective,
            healthy=healthy,
            may_do=may_do,
            escalate_to=escalate_to,
            schedule=schedule,
            min_interval_minutes=min_interval_minutes,
            max_interval_minutes=max_interval_minutes,
            cron_expression=cron_expression,
            time_zone=time_zone,
            action=action,
            vessel_id=vessel_id,
            pipeline=pipeline,
            work_employee=work_employee,
            work_duty=work_duty,
            instructions=instructions,
            catch_up=catch_up,
            state=state,
            reason=reason,
        )

        standing_order_request.additional_properties = d
        return standing_order_request

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
