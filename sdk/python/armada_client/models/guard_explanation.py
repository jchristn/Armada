from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_action_enum import GuardActionEnum
from ..models.guard_enum import GuardEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.guard_limit_in_force import GuardLimitInForce


T = TypeVar("T", bound="GuardExplanation")

_WIRE_NAMES = camel_names(
    "Guard",
    "Counts",
    "Action",
    "Escalates",
    "TripsAtLimit",
    "Advice",
    "Limits",
)


@_attrs_define
class GuardExplanation:
    """
    Attributes:
        guard (GuardEnum):
        counts (str):
        action (GuardActionEnum):
        escalates (bool):
        trips_at_limit (bool):
        advice (str):
        limits (list[GuardLimitInForce]):
    """

    guard: GuardEnum
    counts: str
    action: GuardActionEnum
    escalates: bool
    trips_at_limit: bool
    advice: str
    limits: list[GuardLimitInForce]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        guard = self.guard.value

        counts = self.counts

        action = self.action.value

        escalates = self.escalates

        trips_at_limit = self.trips_at_limit

        advice = self.advice

        limits = []
        for limits_item_data in self.limits:
            limits_item = limits_item_data.to_dict()
            limits.append(limits_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Guard": guard,
                "Counts": counts,
                "Action": action,
                "Escalates": escalates,
                "TripsAtLimit": trips_at_limit,
                "Advice": advice,
                "Limits": limits,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.guard_limit_in_force import GuardLimitInForce  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        guard = GuardEnum(d.pop("Guard"))

        counts = d.pop("Counts")

        action = GuardActionEnum(d.pop("Action"))

        escalates = d.pop("Escalates")

        trips_at_limit = d.pop("TripsAtLimit")

        advice = d.pop("Advice")

        limits = []
        _limits = d.pop("Limits")
        for limits_item_data in _limits:
            limits_item = GuardLimitInForce.from_dict(limits_item_data)

            limits.append(limits_item)

        guard_explanation = cls(
            guard=guard,
            counts=counts,
            action=action,
            escalates=escalates,
            trips_at_limit=trips_at_limit,
            advice=advice,
            limits=limits,
        )

        guard_explanation.additional_properties = d
        return guard_explanation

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
