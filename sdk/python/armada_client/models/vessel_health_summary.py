from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="VesselHealthSummary")

_WIRE_NAMES = camel_names(
    "TotalVessels",
    "Pass",
    "Warn",
    "Fail",
    "Unknown",
    "NotApplicable",
    "NotEvaluated",
    "OutdatedMajorVessels",
    "HighOrCriticalVulnerabilityVessels",
)


@_attrs_define
class VesselHealthSummary:
    """
    Attributes:
        total_vessels (int):
        pass_ (int):
        warn (int):
        fail (int):
        unknown (int):
        not_applicable (int):
        not_evaluated (int):
        outdated_major_vessels (int):
        high_or_critical_vulnerability_vessels (int):
    """

    total_vessels: int
    pass_: int
    warn: int
    fail: int
    unknown: int
    not_applicable: int
    not_evaluated: int
    outdated_major_vessels: int
    high_or_critical_vulnerability_vessels: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        total_vessels = self.total_vessels

        pass_ = self.pass_

        warn = self.warn

        fail = self.fail

        unknown = self.unknown

        not_applicable = self.not_applicable

        not_evaluated = self.not_evaluated

        outdated_major_vessels = self.outdated_major_vessels

        high_or_critical_vulnerability_vessels = self.high_or_critical_vulnerability_vessels

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TotalVessels": total_vessels,
                "Pass": pass_,
                "Warn": warn,
                "Fail": fail,
                "Unknown": unknown,
                "NotApplicable": not_applicable,
                "NotEvaluated": not_evaluated,
                "OutdatedMajorVessels": outdated_major_vessels,
                "HighOrCriticalVulnerabilityVessels": high_or_critical_vulnerability_vessels,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        total_vessels = d.pop("TotalVessels")

        pass_ = d.pop("Pass")

        warn = d.pop("Warn")

        fail = d.pop("Fail")

        unknown = d.pop("Unknown")

        not_applicable = d.pop("NotApplicable")

        not_evaluated = d.pop("NotEvaluated")

        outdated_major_vessels = d.pop("OutdatedMajorVessels")

        high_or_critical_vulnerability_vessels = d.pop("HighOrCriticalVulnerabilityVessels")

        vessel_health_summary = cls(
            total_vessels=total_vessels,
            pass_=pass_,
            warn=warn,
            fail=fail,
            unknown=unknown,
            not_applicable=not_applicable,
            not_evaluated=not_evaluated,
            outdated_major_vessels=outdated_major_vessels,
            high_or_critical_vulnerability_vessels=high_or_critical_vulnerability_vessels,
        )

        vessel_health_summary.additional_properties = d
        return vessel_health_summary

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
