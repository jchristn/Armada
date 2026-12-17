from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageCaptureSettingsInput")

_WIRE_NAMES = camel_names(
    "Enabled",
    "DefaultsRevision",
    "MinimumIntervalSeconds",
    "AllowPtyFallback",
    "ProbeTimeoutSeconds",
    "MaximumConcurrentProbes",
    "MaximumConcurrentProbesPerHost",
    "MaximumBackoffSeconds",
    "MaximumExcerptBytes",
    "RawSnapshotRetentionDays",
    "RollupRetentionDays",
)


@_attrs_define
class UsageCaptureSettingsInput:
    """
    Attributes:
        enabled (bool | None | Unset):
        defaults_revision (int | Unset):
        minimum_interval_seconds (int | Unset):
        allow_pty_fallback (bool | None | Unset):
        probe_timeout_seconds (int | Unset):
        maximum_concurrent_probes (int | Unset):
        maximum_concurrent_probes_per_host (int | Unset):
        maximum_backoff_seconds (int | Unset):
        maximum_excerpt_bytes (int | Unset):
        raw_snapshot_retention_days (int | Unset):
        rollup_retention_days (int | Unset):
    """

    enabled: bool | None | Unset = UNSET
    defaults_revision: int | Unset = UNSET
    minimum_interval_seconds: int | Unset = UNSET
    allow_pty_fallback: bool | None | Unset = UNSET
    probe_timeout_seconds: int | Unset = UNSET
    maximum_concurrent_probes: int | Unset = UNSET
    maximum_concurrent_probes_per_host: int | Unset = UNSET
    maximum_backoff_seconds: int | Unset = UNSET
    maximum_excerpt_bytes: int | Unset = UNSET
    raw_snapshot_retention_days: int | Unset = UNSET
    rollup_retention_days: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled: bool | None | Unset
        if isinstance(self.enabled, Unset):
            enabled = UNSET
        else:
            enabled = self.enabled

        defaults_revision = self.defaults_revision

        minimum_interval_seconds = self.minimum_interval_seconds

        allow_pty_fallback: bool | None | Unset
        if isinstance(self.allow_pty_fallback, Unset):
            allow_pty_fallback = UNSET
        else:
            allow_pty_fallback = self.allow_pty_fallback

        probe_timeout_seconds = self.probe_timeout_seconds

        maximum_concurrent_probes = self.maximum_concurrent_probes

        maximum_concurrent_probes_per_host = self.maximum_concurrent_probes_per_host

        maximum_backoff_seconds = self.maximum_backoff_seconds

        maximum_excerpt_bytes = self.maximum_excerpt_bytes

        raw_snapshot_retention_days = self.raw_snapshot_retention_days

        rollup_retention_days = self.rollup_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if defaults_revision is not UNSET:
            field_dict["DefaultsRevision"] = defaults_revision
        if minimum_interval_seconds is not UNSET:
            field_dict["MinimumIntervalSeconds"] = minimum_interval_seconds
        if allow_pty_fallback is not UNSET:
            field_dict["AllowPtyFallback"] = allow_pty_fallback
        if probe_timeout_seconds is not UNSET:
            field_dict["ProbeTimeoutSeconds"] = probe_timeout_seconds
        if maximum_concurrent_probes is not UNSET:
            field_dict["MaximumConcurrentProbes"] = maximum_concurrent_probes
        if maximum_concurrent_probes_per_host is not UNSET:
            field_dict["MaximumConcurrentProbesPerHost"] = maximum_concurrent_probes_per_host
        if maximum_backoff_seconds is not UNSET:
            field_dict["MaximumBackoffSeconds"] = maximum_backoff_seconds
        if maximum_excerpt_bytes is not UNSET:
            field_dict["MaximumExcerptBytes"] = maximum_excerpt_bytes
        if raw_snapshot_retention_days is not UNSET:
            field_dict["RawSnapshotRetentionDays"] = raw_snapshot_retention_days
        if rollup_retention_days is not UNSET:
            field_dict["RollupRetentionDays"] = rollup_retention_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        enabled = _parse_enabled(d.pop("Enabled", UNSET))

        defaults_revision = d.pop("DefaultsRevision", UNSET)

        minimum_interval_seconds = d.pop("MinimumIntervalSeconds", UNSET)

        def _parse_allow_pty_fallback(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        allow_pty_fallback = _parse_allow_pty_fallback(d.pop("AllowPtyFallback", UNSET))

        probe_timeout_seconds = d.pop("ProbeTimeoutSeconds", UNSET)

        maximum_concurrent_probes = d.pop("MaximumConcurrentProbes", UNSET)

        maximum_concurrent_probes_per_host = d.pop("MaximumConcurrentProbesPerHost", UNSET)

        maximum_backoff_seconds = d.pop("MaximumBackoffSeconds", UNSET)

        maximum_excerpt_bytes = d.pop("MaximumExcerptBytes", UNSET)

        raw_snapshot_retention_days = d.pop("RawSnapshotRetentionDays", UNSET)

        rollup_retention_days = d.pop("RollupRetentionDays", UNSET)

        usage_capture_settings_input = cls(
            enabled=enabled,
            defaults_revision=defaults_revision,
            minimum_interval_seconds=minimum_interval_seconds,
            allow_pty_fallback=allow_pty_fallback,
            probe_timeout_seconds=probe_timeout_seconds,
            maximum_concurrent_probes=maximum_concurrent_probes,
            maximum_concurrent_probes_per_host=maximum_concurrent_probes_per_host,
            maximum_backoff_seconds=maximum_backoff_seconds,
            maximum_excerpt_bytes=maximum_excerpt_bytes,
            raw_snapshot_retention_days=raw_snapshot_retention_days,
            rollup_retention_days=rollup_retention_days,
        )

        usage_capture_settings_input.additional_properties = d
        return usage_capture_settings_input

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
