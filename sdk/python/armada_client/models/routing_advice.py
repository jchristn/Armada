from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.routing_advice_action_enum import RoutingAdviceActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RoutingAdvice")

_WIRE_NAMES = camel_names(
    "Action",
    "RuleId",
    "Reason",
    "Message",
    "MissionId",
    "FromEmployee",
    "FromDuty",
    "ToEmployee",
    "ToEmployeeId",
    "ToDuty",
    "ReviewEmployee",
)


@_attrs_define
class RoutingAdvice:
    """
    Attributes:
        action (RoutingAdviceActionEnum):
        rule_id (str):
        reason (str):
        message (str):
        mission_id (None | str | Unset):
        from_employee (None | str | Unset):
        from_duty (DutyEnum | None | Unset):
        to_employee (None | str | Unset):
        to_employee_id (None | str | Unset):
        to_duty (DutyEnum | None | Unset):
        review_employee (None | str | Unset):
    """

    action: RoutingAdviceActionEnum
    rule_id: str
    reason: str
    message: str
    mission_id: None | str | Unset = UNSET
    from_employee: None | str | Unset = UNSET
    from_duty: DutyEnum | None | Unset = UNSET
    to_employee: None | str | Unset = UNSET
    to_employee_id: None | str | Unset = UNSET
    to_duty: DutyEnum | None | Unset = UNSET
    review_employee: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        action = self.action.value

        rule_id = self.rule_id

        reason = self.reason

        message = self.message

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Action": action,
                "RuleId": rule_id,
                "Reason": reason,
                "Message": message,
            }
        )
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

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        action = RoutingAdviceActionEnum(d.pop("Action"))

        rule_id = d.pop("RuleId")

        reason = d.pop("Reason")

        message = d.pop("Message")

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

        routing_advice = cls(
            action=action,
            rule_id=rule_id,
            reason=reason,
            message=message,
            mission_id=mission_id,
            from_employee=from_employee,
            from_duty=from_duty,
            to_employee=to_employee,
            to_employee_id=to_employee_id,
            to_duty=to_duty,
            review_employee=review_employee,
        )

        routing_advice.additional_properties = d
        return routing_advice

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
