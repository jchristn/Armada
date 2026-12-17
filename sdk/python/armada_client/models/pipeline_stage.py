from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.review_deny_action_enum import ReviewDenyActionEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target import CaptainTarget


T = TypeVar("T", bound="PipelineStage")

_WIRE_NAMES = camel_names(
    "Id",
    "Order",
    "EmployeeName",
    "IsOptional",
    "RequiresReview",
    "ReviewDenyAction",
    "PipelineId",
    "EmployeeId",
    "Duty",
    "Description",
    "CaptainTarget",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "OverrunAction",
)


@_attrs_define
class PipelineStage:
    """
    Attributes:
        id (str):
        order (int):
        employee_name (str):
        is_optional (bool):
        requires_review (bool):
        review_deny_action (ReviewDenyActionEnum):
        pipeline_id (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        description (None | str | Unset):
        captain_target (CaptainTarget | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        overrun_action (None | StageOverrunActionEnum | Unset):
    """

    id: str
    order: int
    employee_name: str
    is_optional: bool
    requires_review: bool
    review_deny_action: ReviewDenyActionEnum
    pipeline_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    description: None | str | Unset = UNSET
    captain_target: CaptainTarget | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        id = self.id

        order = self.order

        employee_name = self.employee_name

        is_optional = self.is_optional

        requires_review = self.requires_review

        review_deny_action = self.review_deny_action.value

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTarget):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        first_response_timeout_ms: int | None | Unset
        if isinstance(self.first_response_timeout_ms, Unset):
            first_response_timeout_ms = UNSET
        else:
            first_response_timeout_ms = self.first_response_timeout_ms

        stage_budget_minutes: int | None | Unset
        if isinstance(self.stage_budget_minutes, Unset):
            stage_budget_minutes = UNSET
        else:
            stage_budget_minutes = self.stage_budget_minutes

        overrun_action: None | str | Unset
        if isinstance(self.overrun_action, Unset):
            overrun_action = UNSET
        elif isinstance(self.overrun_action, StageOverrunActionEnum):
            overrun_action = self.overrun_action.value
        else:
            overrun_action = self.overrun_action

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Order": order,
                "EmployeeName": employee_name,
                "IsOptional": is_optional,
                "RequiresReview": requires_review,
                "ReviewDenyAction": review_deny_action,
            }
        )
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if description is not UNSET:
            field_dict["Description"] = description
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if overrun_action is not UNSET:
            field_dict["OverrunAction"] = overrun_action

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        order = d.pop("Order")

        employee_name = d.pop("EmployeeName")

        is_optional = d.pop("IsOptional")

        requires_review = d.pop("RequiresReview")

        review_deny_action = ReviewDenyActionEnum(d.pop("ReviewDenyAction"))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_captain_target(data: object) -> CaptainTarget | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTarget.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTarget | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_first_response_timeout_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_timeout_ms = _parse_first_response_timeout_ms(d.pop("FirstResponseTimeoutMs", UNSET))

        def _parse_stage_budget_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_budget_minutes = _parse_stage_budget_minutes(d.pop("StageBudgetMinutes", UNSET))

        def _parse_overrun_action(data: object) -> None | StageOverrunActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                overrun_action_type_0 = StageOverrunActionEnum(data)

                return overrun_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageOverrunActionEnum | Unset, data)

        overrun_action = _parse_overrun_action(d.pop("OverrunAction", UNSET))

        pipeline_stage = cls(
            id=id,
            order=order,
            employee_name=employee_name,
            is_optional=is_optional,
            requires_review=requires_review,
            review_deny_action=review_deny_action,
            pipeline_id=pipeline_id,
            employee_id=employee_id,
            duty=duty,
            description=description,
            captain_target=captain_target,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            overrun_action=overrun_action,
        )

        pipeline_stage.additional_properties = d
        return pipeline_stage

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
