from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ConcurrencySettings")

_WIRE_NAMES = camel_names(
    "DefaultVesselMaxParallelVoyages",
    "DefaultVesselMaxParallelMissionsPerVoyage",
    "DefaultCliCaptainMaxConcurrency",
    "DefaultEndpointCaptainMaxConcurrency",
    "MaxCaptainConcurrency",
    "MaxHierarchyDepth",
    "StarvationWarningMinutes",
    "AdmissionLockTimeoutSeconds",
    "WaitIntervalRetentionDays",
)


@_attrs_define
class ConcurrencySettings:
    """
    Attributes:
        default_vessel_max_parallel_voyages (int):
        default_vessel_max_parallel_missions_per_voyage (int):
        default_cli_captain_max_concurrency (int):
        default_endpoint_captain_max_concurrency (int):
        max_captain_concurrency (int):
        max_hierarchy_depth (int):
        starvation_warning_minutes (int):
        admission_lock_timeout_seconds (int):
        wait_interval_retention_days (int):
    """

    default_vessel_max_parallel_voyages: int
    default_vessel_max_parallel_missions_per_voyage: int
    default_cli_captain_max_concurrency: int
    default_endpoint_captain_max_concurrency: int
    max_captain_concurrency: int
    max_hierarchy_depth: int
    starvation_warning_minutes: int
    admission_lock_timeout_seconds: int
    wait_interval_retention_days: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        default_vessel_max_parallel_voyages = self.default_vessel_max_parallel_voyages

        default_vessel_max_parallel_missions_per_voyage = self.default_vessel_max_parallel_missions_per_voyage

        default_cli_captain_max_concurrency = self.default_cli_captain_max_concurrency

        default_endpoint_captain_max_concurrency = self.default_endpoint_captain_max_concurrency

        max_captain_concurrency = self.max_captain_concurrency

        max_hierarchy_depth = self.max_hierarchy_depth

        starvation_warning_minutes = self.starvation_warning_minutes

        admission_lock_timeout_seconds = self.admission_lock_timeout_seconds

        wait_interval_retention_days = self.wait_interval_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DefaultVesselMaxParallelVoyages": default_vessel_max_parallel_voyages,
                "DefaultVesselMaxParallelMissionsPerVoyage": default_vessel_max_parallel_missions_per_voyage,
                "DefaultCliCaptainMaxConcurrency": default_cli_captain_max_concurrency,
                "DefaultEndpointCaptainMaxConcurrency": default_endpoint_captain_max_concurrency,
                "MaxCaptainConcurrency": max_captain_concurrency,
                "MaxHierarchyDepth": max_hierarchy_depth,
                "StarvationWarningMinutes": starvation_warning_minutes,
                "AdmissionLockTimeoutSeconds": admission_lock_timeout_seconds,
                "WaitIntervalRetentionDays": wait_interval_retention_days,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        default_vessel_max_parallel_voyages = d.pop("DefaultVesselMaxParallelVoyages")

        default_vessel_max_parallel_missions_per_voyage = d.pop("DefaultVesselMaxParallelMissionsPerVoyage")

        default_cli_captain_max_concurrency = d.pop("DefaultCliCaptainMaxConcurrency")

        default_endpoint_captain_max_concurrency = d.pop("DefaultEndpointCaptainMaxConcurrency")

        max_captain_concurrency = d.pop("MaxCaptainConcurrency")

        max_hierarchy_depth = d.pop("MaxHierarchyDepth")

        starvation_warning_minutes = d.pop("StarvationWarningMinutes")

        admission_lock_timeout_seconds = d.pop("AdmissionLockTimeoutSeconds")

        wait_interval_retention_days = d.pop("WaitIntervalRetentionDays")

        concurrency_settings = cls(
            default_vessel_max_parallel_voyages=default_vessel_max_parallel_voyages,
            default_vessel_max_parallel_missions_per_voyage=default_vessel_max_parallel_missions_per_voyage,
            default_cli_captain_max_concurrency=default_cli_captain_max_concurrency,
            default_endpoint_captain_max_concurrency=default_endpoint_captain_max_concurrency,
            max_captain_concurrency=max_captain_concurrency,
            max_hierarchy_depth=max_hierarchy_depth,
            starvation_warning_minutes=starvation_warning_minutes,
            admission_lock_timeout_seconds=admission_lock_timeout_seconds,
            wait_interval_retention_days=wait_interval_retention_days,
        )

        concurrency_settings.additional_properties = d
        return concurrency_settings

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
