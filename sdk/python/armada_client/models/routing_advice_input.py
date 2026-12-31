from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.routing_advice_action_enum import RoutingAdviceActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RoutingAdviceInput")

_WIRE_NAMES = camel_names(
    "Action",
    "RuleId",
    "MissionId",
    "FromEmployee",
    "FromDuty",
    "ToEmployee",
    "ToEmployeeId",
    "ToDuty",
    "ReviewEmployee",
    "Reason",
    "Message",
)


@_attrs_define
class RoutingAdviceInput:
    """
    Attributes:
        action (RoutingAdviceActionEnum | Unset):
        rule_id (str | Unset):
        mission_id (None | str | Unset):
        from_employee (None | str | Unset):
        from_duty (DutyEnum | None | Unset):
        to_employee (None | str | Unset):
        to_employee_id (None | str | Unset):
        to_duty (DutyEnum | None | Unset):
        review_employee (None | str | Unset):
        reason (str | Unset):
        message (str | Unset):
    """

    action: RoutingAdviceActionEnum | Unset = UNSET
    rule_id: str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    from_employee: None | str | Unset = UNSET
    from_duty: DutyEnum | None | Unset = UNSET
    to_employee: None | str | Unset = UNSET
    to_employee_id: None | str | Unset = UNSET
    to_duty: DutyEnum | None | Unset = UNSET
    review_employee: None | str | Unset = UNSET
    reason: str | Unset = UNSET
    message: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        action: str | Unset = UNSET
        if not isinstance(self.action, Unset):
            action = self.action.value

        rule_id = self.rule_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        from_employee: None | str | Unset
        if isinstance(self.from_employee, Unset):
            from_employee = UNSET
        else:
            from_employee = self.from_employee

        from_duty: None | str | Unset
        if isinstance(self.from_duty, Unset):
            from_duty = UNSET
        elif isinstance(self.from_duty, DutyEnum):
            from_duty = self.from_duty.value
        else:
            from_duty = self.from_duty

        to_employee: None | str | Unset
        if isinstance(self.to_employee, Unset):
            to_employee = UNSET
        else:
            to_employee = self.to_employee

        to_employee_id: None | str | Unset
        if isinstance(self.to_employee_id, Unset):
            to_employee_id = UNSET
        else:
            to_employee_id = self.to_employee_id

        to_duty: None | str | Unset
        if isinstance(self.to_duty, Unset):
            to_duty = UNSET
        elif isinstance(self.to_duty, DutyEnum):
            to_duty = self.to_duty.value
        else:
            to_duty = self.to_duty

        review_employee: None | str | Unset
        if isinstance(self.review_employee, Unset):
            review_employee = UNSET
        else:
            review_employee = self.review_employee

        reason = self.reason

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if action is not UNSET:
            field_dict["Action"] = action
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if from_employee is not UNSET:
            field_dict["FromEmployee"] = from_employee
        if from_duty is not UNSET:
            field_dict["FromDuty"] = from_duty
        if to_employee is not UNSET:
            field_dict["ToEmployee"] = to_employee
        if to_employee_id is not UNSET:
            field_dict["ToEmployeeId"] = to_employee_id
        if to_duty is not UNSET:
            field_dict["ToDuty"] = to_duty
        if review_employee is not UNSET:
            field_dict["ReviewEmployee"] = review_employee
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _action = d.pop("Action", UNSET)
        action: RoutingAdviceActionEnum | Unset
        if isinstance(_action, Unset):
            action = UNSET
        else:
            action = RoutingAdviceActionEnum(_action)

        rule_id = d.pop("RuleId", UNSET)

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_from_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_employee = _parse_from_employee(d.pop("FromEmployee", UNSET))

        def _parse_from_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_duty_type_0 = DutyEnum(data)

                return from_duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        from_duty = _parse_from_duty(d.pop("FromDuty", UNSET))

        def _parse_to_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_employee = _parse_to_employee(d.pop("ToEmployee", UNSET))

        def _parse_to_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_employee_id = _parse_to_employee_id(d.pop("ToEmployeeId", UNSET))

        def _parse_to_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_duty_type_0 = DutyEnum(data)

                return to_duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        to_duty = _parse_to_duty(d.pop("ToDuty", UNSET))

        def _parse_review_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        review_employee = _parse_review_employee(d.pop("ReviewEmployee", UNSET))

        reason = d.pop("Reason", UNSET)

        message = d.pop("Message", UNSET)

        routing_advice_input = cls(
            action=action,
            rule_id=rule_id,
            mission_id=mission_id,
            from_employee=from_employee,
            from_duty=from_duty,
            to_employee=to_employee,
            to_employee_id=to_employee_id,
            to_duty=to_duty,
            review_employee=review_employee,
            reason=reason,
            message=message,
        )

        routing_advice_input.additional_properties = d
        return routing_advice_input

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
