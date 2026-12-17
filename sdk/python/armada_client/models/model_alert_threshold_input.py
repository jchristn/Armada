from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelAlertThresholdInput")

_WIRE_NAMES = camel_names(
    "Employee",
    "FirstPassMinRate",
    "FirstPassMinMissions",
    "TierUpsInARow",
    "ProtocolRepairMaxRate",
    "ProtocolRepairMinAttempts",
    "CostMedianMultiplier",
    "CostMinAccepted",
)


@_attrs_define
class ModelAlertThresholdInput:
    """
    Attributes:
        employee (None | str | Unset):
        first_pass_min_rate (float | None | Unset):
        first_pass_min_missions (int | None | Unset):
        tier_ups_in_a_row (int | None | Unset):
        protocol_repair_max_rate (float | None | Unset):
        protocol_repair_min_attempts (int | None | Unset):
        cost_median_multiplier (float | None | Unset):
        cost_min_accepted (int | None | Unset):
    """

    employee: None | str | Unset = UNSET
    first_pass_min_rate: float | None | Unset = UNSET
    first_pass_min_missions: int | None | Unset = UNSET
    tier_ups_in_a_row: int | None | Unset = UNSET
    protocol_repair_max_rate: float | None | Unset = UNSET
    protocol_repair_min_attempts: int | None | Unset = UNSET
    cost_median_multiplier: float | None | Unset = UNSET
    cost_min_accepted: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        first_pass_min_rate: float | None | Unset
        if isinstance(self.first_pass_min_rate, Unset):
            first_pass_min_rate = UNSET
        else:
            first_pass_min_rate = self.first_pass_min_rate

        first_pass_min_missions: int | None | Unset
        if isinstance(self.first_pass_min_missions, Unset):
            first_pass_min_missions = UNSET
        else:
            first_pass_min_missions = self.first_pass_min_missions

        tier_ups_in_a_row: int | None | Unset
        if isinstance(self.tier_ups_in_a_row, Unset):
            tier_ups_in_a_row = UNSET
        else:
            tier_ups_in_a_row = self.tier_ups_in_a_row

        protocol_repair_max_rate: float | None | Unset
        if isinstance(self.protocol_repair_max_rate, Unset):
            protocol_repair_max_rate = UNSET
        else:
            protocol_repair_max_rate = self.protocol_repair_max_rate

        protocol_repair_min_attempts: int | None | Unset
        if isinstance(self.protocol_repair_min_attempts, Unset):
            protocol_repair_min_attempts = UNSET
        else:
            protocol_repair_min_attempts = self.protocol_repair_min_attempts

        cost_median_multiplier: float | None | Unset
        if isinstance(self.cost_median_multiplier, Unset):
            cost_median_multiplier = UNSET
        else:
            cost_median_multiplier = self.cost_median_multiplier

        cost_min_accepted: int | None | Unset
        if isinstance(self.cost_min_accepted, Unset):
            cost_min_accepted = UNSET
        else:
            cost_min_accepted = self.cost_min_accepted

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if first_pass_min_rate is not UNSET:
            field_dict["FirstPassMinRate"] = first_pass_min_rate
        if first_pass_min_missions is not UNSET:
            field_dict["FirstPassMinMissions"] = first_pass_min_missions
        if tier_ups_in_a_row is not UNSET:
            field_dict["TierUpsInARow"] = tier_ups_in_a_row
        if protocol_repair_max_rate is not UNSET:
            field_dict["ProtocolRepairMaxRate"] = protocol_repair_max_rate
        if protocol_repair_min_attempts is not UNSET:
            field_dict["ProtocolRepairMinAttempts"] = protocol_repair_min_attempts
        if cost_median_multiplier is not UNSET:
            field_dict["CostMedianMultiplier"] = cost_median_multiplier
        if cost_min_accepted is not UNSET:
            field_dict["CostMinAccepted"] = cost_min_accepted

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_first_pass_min_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        first_pass_min_rate = _parse_first_pass_min_rate(d.pop("FirstPassMinRate", UNSET))

        def _parse_first_pass_min_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_pass_min_missions = _parse_first_pass_min_missions(d.pop("FirstPassMinMissions", UNSET))

        def _parse_tier_ups_in_a_row(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tier_ups_in_a_row = _parse_tier_ups_in_a_row(d.pop("TierUpsInARow", UNSET))

        def _parse_protocol_repair_max_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        protocol_repair_max_rate = _parse_protocol_repair_max_rate(d.pop("ProtocolRepairMaxRate", UNSET))

        def _parse_protocol_repair_min_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        protocol_repair_min_attempts = _parse_protocol_repair_min_attempts(d.pop("ProtocolRepairMinAttempts", UNSET))

        def _parse_cost_median_multiplier(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        cost_median_multiplier = _parse_cost_median_multiplier(d.pop("CostMedianMultiplier", UNSET))

        def _parse_cost_min_accepted(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        cost_min_accepted = _parse_cost_min_accepted(d.pop("CostMinAccepted", UNSET))

        model_alert_threshold_input = cls(
            employee=employee,
            first_pass_min_rate=first_pass_min_rate,
            first_pass_min_missions=first_pass_min_missions,
            tier_ups_in_a_row=tier_ups_in_a_row,
            protocol_repair_max_rate=protocol_repair_max_rate,
            protocol_repair_min_attempts=protocol_repair_min_attempts,
            cost_median_multiplier=cost_median_multiplier,
            cost_min_accepted=cost_min_accepted,
        )

        model_alert_threshold_input.additional_properties = d
        return model_alert_threshold_input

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
