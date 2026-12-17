from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConcurrencyPatch")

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
class ConcurrencyPatch:
    """
    Attributes:
        default_vessel_max_parallel_voyages (int | None | Unset):
        default_vessel_max_parallel_missions_per_voyage (int | None | Unset):
        default_cli_captain_max_concurrency (int | None | Unset):
        default_endpoint_captain_max_concurrency (int | None | Unset):
        max_captain_concurrency (int | None | Unset):
        max_hierarchy_depth (int | None | Unset):
        starvation_warning_minutes (int | None | Unset):
        admission_lock_timeout_seconds (int | None | Unset):
        wait_interval_retention_days (int | None | Unset):
    """

    default_vessel_max_parallel_voyages: int | None | Unset = UNSET
    default_vessel_max_parallel_missions_per_voyage: int | None | Unset = UNSET
    default_cli_captain_max_concurrency: int | None | Unset = UNSET
    default_endpoint_captain_max_concurrency: int | None | Unset = UNSET
    max_captain_concurrency: int | None | Unset = UNSET
    max_hierarchy_depth: int | None | Unset = UNSET
    starvation_warning_minutes: int | None | Unset = UNSET
    admission_lock_timeout_seconds: int | None | Unset = UNSET
    wait_interval_retention_days: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        default_vessel_max_parallel_voyages: int | None | Unset
        if isinstance(self.default_vessel_max_parallel_voyages, Unset):
            default_vessel_max_parallel_voyages = UNSET
        else:
            default_vessel_max_parallel_voyages = self.default_vessel_max_parallel_voyages

        default_vessel_max_parallel_missions_per_voyage: int | None | Unset
        if isinstance(self.default_vessel_max_parallel_missions_per_voyage, Unset):
            default_vessel_max_parallel_missions_per_voyage = UNSET
        else:
            default_vessel_max_parallel_missions_per_voyage = self.default_vessel_max_parallel_missions_per_voyage

        default_cli_captain_max_concurrency: int | None | Unset
        if isinstance(self.default_cli_captain_max_concurrency, Unset):
            default_cli_captain_max_concurrency = UNSET
        else:
            default_cli_captain_max_concurrency = self.default_cli_captain_max_concurrency

        default_endpoint_captain_max_concurrency: int | None | Unset
        if isinstance(self.default_endpoint_captain_max_concurrency, Unset):
            default_endpoint_captain_max_concurrency = UNSET
        else:
            default_endpoint_captain_max_concurrency = self.default_endpoint_captain_max_concurrency

        max_captain_concurrency: int | None | Unset
        if isinstance(self.max_captain_concurrency, Unset):
            max_captain_concurrency = UNSET
        else:
            max_captain_concurrency = self.max_captain_concurrency

        max_hierarchy_depth: int | None | Unset
        if isinstance(self.max_hierarchy_depth, Unset):
            max_hierarchy_depth = UNSET
        else:
            max_hierarchy_depth = self.max_hierarchy_depth

        starvation_warning_minutes: int | None | Unset
        if isinstance(self.starvation_warning_minutes, Unset):
            starvation_warning_minutes = UNSET
        else:
            starvation_warning_minutes = self.starvation_warning_minutes

        admission_lock_timeout_seconds: int | None | Unset
        if isinstance(self.admission_lock_timeout_seconds, Unset):
            admission_lock_timeout_seconds = UNSET
        else:
            admission_lock_timeout_seconds = self.admission_lock_timeout_seconds

        wait_interval_retention_days: int | None | Unset
        if isinstance(self.wait_interval_retention_days, Unset):
            wait_interval_retention_days = UNSET
        else:
            wait_interval_retention_days = self.wait_interval_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if default_vessel_max_parallel_voyages is not UNSET:
            field_dict["DefaultVesselMaxParallelVoyages"] = default_vessel_max_parallel_voyages
        if default_vessel_max_parallel_missions_per_voyage is not UNSET:
            field_dict["DefaultVesselMaxParallelMissionsPerVoyage"] = default_vessel_max_parallel_missions_per_voyage
        if default_cli_captain_max_concurrency is not UNSET:
            field_dict["DefaultCliCaptainMaxConcurrency"] = default_cli_captain_max_concurrency
        if default_endpoint_captain_max_concurrency is not UNSET:
            field_dict["DefaultEndpointCaptainMaxConcurrency"] = default_endpoint_captain_max_concurrency
        if max_captain_concurrency is not UNSET:
            field_dict["MaxCaptainConcurrency"] = max_captain_concurrency
        if max_hierarchy_depth is not UNSET:
            field_dict["MaxHierarchyDepth"] = max_hierarchy_depth
        if starvation_warning_minutes is not UNSET:
            field_dict["StarvationWarningMinutes"] = starvation_warning_minutes
        if admission_lock_timeout_seconds is not UNSET:
            field_dict["AdmissionLockTimeoutSeconds"] = admission_lock_timeout_seconds
        if wait_interval_retention_days is not UNSET:
            field_dict["WaitIntervalRetentionDays"] = wait_interval_retention_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_default_vessel_max_parallel_voyages(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        default_vessel_max_parallel_voyages = _parse_default_vessel_max_parallel_voyages(
            d.pop("DefaultVesselMaxParallelVoyages", UNSET)
        )

        def _parse_default_vessel_max_parallel_missions_per_voyage(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        default_vessel_max_parallel_missions_per_voyage = _parse_default_vessel_max_parallel_missions_per_voyage(
            d.pop("DefaultVesselMaxParallelMissionsPerVoyage", UNSET)
        )

        def _parse_default_cli_captain_max_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        default_cli_captain_max_concurrency = _parse_default_cli_captain_max_concurrency(
            d.pop("DefaultCliCaptainMaxConcurrency", UNSET)
        )

        def _parse_default_endpoint_captain_max_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        default_endpoint_captain_max_concurrency = _parse_default_endpoint_captain_max_concurrency(
            d.pop("DefaultEndpointCaptainMaxConcurrency", UNSET)
        )

        def _parse_max_captain_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_captain_concurrency = _parse_max_captain_concurrency(d.pop("MaxCaptainConcurrency", UNSET))

        def _parse_max_hierarchy_depth(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_hierarchy_depth = _parse_max_hierarchy_depth(d.pop("MaxHierarchyDepth", UNSET))

        def _parse_starvation_warning_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        starvation_warning_minutes = _parse_starvation_warning_minutes(d.pop("StarvationWarningMinutes", UNSET))

        def _parse_admission_lock_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        admission_lock_timeout_seconds = _parse_admission_lock_timeout_seconds(
            d.pop("AdmissionLockTimeoutSeconds", UNSET)
        )

        def _parse_wait_interval_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        wait_interval_retention_days = _parse_wait_interval_retention_days(d.pop("WaitIntervalRetentionDays", UNSET))

        concurrency_patch = cls(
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

        concurrency_patch.additional_properties = d
        return concurrency_patch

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
