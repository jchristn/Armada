from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.standing_order_action_enum import StandingOrderActionEnum
from ..models.standing_order_schedule_enum import StandingOrderScheduleEnum
from ..models.wake_catch_up_enum import WakeCatchUpEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StandingOrderDefinition")

_WIRE_NAMES = camel_names(
    "Title",
    "Objective",
    "Schedule",
    "Action",
    "CatchUp",
    "Healthy",
    "MayDo",
    "EscalateTo",
    "MinIntervalMinutes",
    "MaxIntervalMinutes",
    "CronExpression",
    "TimeZone",
    "VesselId",
    "Pipeline",
    "WorkEmployeeId",
    "WorkDuty",
    "Instructions",
)


@_attrs_define
class StandingOrderDefinition:
    """
    Attributes:
        title (str):
        objective (str):
        schedule (StandingOrderScheduleEnum):
        action (StandingOrderActionEnum):
        catch_up (WakeCatchUpEnum):
        healthy (None | str | Unset):
        may_do (None | str | Unset):
        escalate_to (None | str | Unset):
        min_interval_minutes (int | None | Unset):
        max_interval_minutes (int | None | Unset):
        cron_expression (None | str | Unset):
        time_zone (None | str | Unset):
        vessel_id (None | str | Unset):
        pipeline (None | str | Unset):
        work_employee_id (None | str | Unset):
        work_duty (DutyEnum | None | Unset):
        instructions (None | str | Unset):
    """

    title: str
    objective: str
    schedule: StandingOrderScheduleEnum
    action: StandingOrderActionEnum
    catch_up: WakeCatchUpEnum
    healthy: None | str | Unset = UNSET
    may_do: None | str | Unset = UNSET
    escalate_to: None | str | Unset = UNSET
    min_interval_minutes: int | None | Unset = UNSET
    max_interval_minutes: int | None | Unset = UNSET
    cron_expression: None | str | Unset = UNSET
    time_zone: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    work_employee_id: None | str | Unset = UNSET
    work_duty: DutyEnum | None | Unset = UNSET
    instructions: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title = self.title

        objective = self.objective

        schedule = self.schedule.value

        action = self.action.value

        catch_up = self.catch_up.value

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

        work_employee_id: None | str | Unset
        if isinstance(self.work_employee_id, Unset):
            work_employee_id = UNSET
        else:
            work_employee_id = self.work_employee_id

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Title": title,
                "Objective": objective,
                "Schedule": schedule,
                "Action": action,
                "CatchUp": catch_up,
            }
        )
        if healthy is not UNSET:
            field_dict["Healthy"] = healthy
        if may_do is not UNSET:
            field_dict["MayDo"] = may_do
        if escalate_to is not UNSET:
            field_dict["EscalateTo"] = escalate_to
        if min_interval_minutes is not UNSET:
            field_dict["MinIntervalMinutes"] = min_interval_minutes
        if max_interval_minutes is not UNSET:
            field_dict["MaxIntervalMinutes"] = max_interval_minutes
        if cron_expression is not UNSET:
            field_dict["CronExpression"] = cron_expression
        if time_zone is not UNSET:
            field_dict["TimeZone"] = time_zone
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if work_employee_id is not UNSET:
            field_dict["WorkEmployeeId"] = work_employee_id
        if work_duty is not UNSET:
            field_dict["WorkDuty"] = work_duty
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        title = d.pop("Title")

        objective = d.pop("Objective")

        schedule = StandingOrderScheduleEnum(d.pop("Schedule"))

        action = StandingOrderActionEnum(d.pop("Action"))

        catch_up = WakeCatchUpEnum(d.pop("CatchUp"))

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

        def _parse_work_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        work_employee_id = _parse_work_employee_id(d.pop("WorkEmployeeId", UNSET))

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

        standing_order_definition = cls(
            title=title,
            objective=objective,
            schedule=schedule,
            action=action,
            catch_up=catch_up,
            healthy=healthy,
            may_do=may_do,
            escalate_to=escalate_to,
            min_interval_minutes=min_interval_minutes,
            max_interval_minutes=max_interval_minutes,
            cron_expression=cron_expression,
            time_zone=time_zone,
            vessel_id=vessel_id,
            pipeline=pipeline,
            work_employee_id=work_employee_id,
            work_duty=work_duty,
            instructions=instructions,
        )

        standing_order_definition.additional_properties = d
        return standing_order_definition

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
