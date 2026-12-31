from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.objective_kind_enum import ObjectiveKindEnum
from ..models.objective_priority_enum import ObjectivePriorityEnum
from ..models.trigger_fire_outcome_enum import TriggerFireOutcomeEnum
from ..models.trigger_start_kind_enum import TriggerStartKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.trigger_fire import TriggerFire


T = TypeVar("T", bound="TriggerTestResult")

_WIRE_NAMES = camel_names(
    "TriggerId",
    "Outcome",
    "AuthorityKinds",
    "Explanation",
    "WouldStart",
    "EmployeeId",
    "EmployeeName",
    "WorkEmployeeName",
    "ObjectiveSourceId",
    "ObjectiveTitle",
    "ObjectiveKind",
    "ObjectivePriority",
    "Delivered",
    "Fire",
)


@_attrs_define
class TriggerTestResult:
    """
    Attributes:
        trigger_id (str):
        outcome (TriggerFireOutcomeEnum):
        authority_kinds (list[AuthorityKindEnum]):
        explanation (str):
        would_start (None | TriggerStartKindEnum | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        work_employee_name (None | str | Unset):
        objective_source_id (None | str | Unset):
        objective_title (None | str | Unset):
        objective_kind (None | ObjectiveKindEnum | Unset):
        objective_priority (None | ObjectivePriorityEnum | Unset):
        delivered (None | str | Unset):
        fire (None | TriggerFire | Unset):
    """

    trigger_id: str
    outcome: TriggerFireOutcomeEnum
    authority_kinds: list[AuthorityKindEnum]
    explanation: str
    would_start: None | TriggerStartKindEnum | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    work_employee_name: None | str | Unset = UNSET
    objective_source_id: None | str | Unset = UNSET
    objective_title: None | str | Unset = UNSET
    objective_kind: None | ObjectiveKindEnum | Unset = UNSET
    objective_priority: None | ObjectivePriorityEnum | Unset = UNSET
    delivered: None | str | Unset = UNSET
    fire: None | TriggerFire | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.trigger_fire import TriggerFire  # noqa: PLC0415

        trigger_id = self.trigger_id

        outcome = self.outcome.value

        authority_kinds = []
        for authority_kinds_item_data in self.authority_kinds:
            authority_kinds_item = authority_kinds_item_data.value
            authority_kinds.append(authority_kinds_item)

        explanation = self.explanation

        would_start: None | str | Unset
        if isinstance(self.would_start, Unset):
            would_start = UNSET
        elif isinstance(self.would_start, TriggerStartKindEnum):
            would_start = self.would_start.value
        else:
            would_start = self.would_start

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        work_employee_name: None | str | Unset
        if isinstance(self.work_employee_name, Unset):
            work_employee_name = UNSET
        else:
            work_employee_name = self.work_employee_name

        objective_source_id: None | str | Unset
        if isinstance(self.objective_source_id, Unset):
            objective_source_id = UNSET
        else:
            objective_source_id = self.objective_source_id

        objective_title: None | str | Unset
        if isinstance(self.objective_title, Unset):
            objective_title = UNSET
        else:
            objective_title = self.objective_title

        objective_kind: None | str | Unset
        if isinstance(self.objective_kind, Unset):
            objective_kind = UNSET
        elif isinstance(self.objective_kind, ObjectiveKindEnum):
            objective_kind = self.objective_kind.value
        else:
            objective_kind = self.objective_kind

        objective_priority: None | str | Unset
        if isinstance(self.objective_priority, Unset):
            objective_priority = UNSET
        elif isinstance(self.objective_priority, ObjectivePriorityEnum):
            objective_priority = self.objective_priority.value
        else:
            objective_priority = self.objective_priority

        delivered: None | str | Unset
        if isinstance(self.delivered, Unset):
            delivered = UNSET
        else:
            delivered = self.delivered

        fire: dict[str, Any] | None | Unset
        if isinstance(self.fire, Unset):
            fire = UNSET
        elif isinstance(self.fire, TriggerFire):
            fire = self.fire.to_dict()
        else:
            fire = self.fire

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TriggerId": trigger_id,
                "Outcome": outcome,
                "AuthorityKinds": authority_kinds,
                "Explanation": explanation,
            }
        )
        if would_start is not UNSET:
            field_dict["WouldStart"] = would_start
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if work_employee_name is not UNSET:
            field_dict["WorkEmployeeName"] = work_employee_name
        if objective_source_id is not UNSET:
            field_dict["ObjectiveSourceId"] = objective_source_id
        if objective_title is not UNSET:
            field_dict["ObjectiveTitle"] = objective_title
        if objective_kind is not UNSET:
            field_dict["ObjectiveKind"] = objective_kind
        if objective_priority is not UNSET:
            field_dict["ObjectivePriority"] = objective_priority
        if delivered is not UNSET:
            field_dict["Delivered"] = delivered
        if fire is not UNSET:
            field_dict["Fire"] = fire

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.trigger_fire import TriggerFire  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        trigger_id = d.pop("TriggerId")

        outcome = TriggerFireOutcomeEnum(d.pop("Outcome"))

        authority_kinds = []
        _authority_kinds = d.pop("AuthorityKinds")
        for authority_kinds_item_data in _authority_kinds:
            authority_kinds_item = AuthorityKindEnum(authority_kinds_item_data)

            authority_kinds.append(authority_kinds_item)

        explanation = d.pop("Explanation")

        def _parse_would_start(data: object) -> None | TriggerStartKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                would_start_type_0 = TriggerStartKindEnum(data)

                return would_start_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerStartKindEnum | Unset, data)

        would_start = _parse_would_start(d.pop("WouldStart", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_work_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        work_employee_name = _parse_work_employee_name(d.pop("WorkEmployeeName", UNSET))

        def _parse_objective_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_source_id = _parse_objective_source_id(d.pop("ObjectiveSourceId", UNSET))

        def _parse_objective_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_title = _parse_objective_title(d.pop("ObjectiveTitle", UNSET))

        def _parse_objective_kind(data: object) -> None | ObjectiveKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                objective_kind_type_0 = ObjectiveKindEnum(data)

                return objective_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveKindEnum | Unset, data)

        objective_kind = _parse_objective_kind(d.pop("ObjectiveKind", UNSET))

        def _parse_objective_priority(data: object) -> None | ObjectivePriorityEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                objective_priority_type_0 = ObjectivePriorityEnum(data)

                return objective_priority_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectivePriorityEnum | Unset, data)

        objective_priority = _parse_objective_priority(d.pop("ObjectivePriority", UNSET))

        def _parse_delivered(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        delivered = _parse_delivered(d.pop("Delivered", UNSET))

        def _parse_fire(data: object) -> None | TriggerFire | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                fire_type_0 = TriggerFire.from_dict(data)

                return fire_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerFire | Unset, data)

        fire = _parse_fire(d.pop("Fire", UNSET))

        trigger_test_result = cls(
            trigger_id=trigger_id,
            outcome=outcome,
            authority_kinds=authority_kinds,
            explanation=explanation,
            would_start=would_start,
            employee_id=employee_id,
            employee_name=employee_name,
            work_employee_name=work_employee_name,
            objective_source_id=objective_source_id,
            objective_title=objective_title,
            objective_kind=objective_kind,
            objective_priority=objective_priority,
            delivered=delivered,
            fire=fire,
        )

        trigger_test_result.additional_properties = d
        return trigger_test_result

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
