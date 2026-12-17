from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageCaptureSettings")

_WIRE_NAMES = camel_names(
    "EffectiveEnabled",
    "DefaultsRevision",
    "MinimumIntervalSeconds",
    "EffectiveAllowPtyFallback",
    "ProbeTimeoutSeconds",
    "MaximumConcurrentProbes",
    "MaximumConcurrentProbesPerHost",
    "MaximumBackoffSeconds",
    "MaximumExcerptBytes",
    "RawSnapshotRetentionDays",
    "RollupRetentionDays",
    "Enabled",
    "AllowPtyFallback",
)


@_attrs_define
class UsageCaptureSettings:
    """
    Attributes:
        effective_enabled (bool):
        defaults_revision (int):
        minimum_interval_seconds (int):
        effective_allow_pty_fallback (bool):
        probe_timeout_seconds (int):
        maximum_concurrent_probes (int):
        maximum_concurrent_probes_per_host (int):
        maximum_backoff_seconds (int):
        maximum_excerpt_bytes (int):
        raw_snapshot_retention_days (int):
        rollup_retention_days (int):
        enabled (bool | None | Unset):
        allow_pty_fallback (bool | None | Unset):
    """

    effective_enabled: bool
    defaults_revision: int
    minimum_interval_seconds: int
    effective_allow_pty_fallback: bool
    probe_timeout_seconds: int
    maximum_concurrent_probes: int
    maximum_concurrent_probes_per_host: int
    maximum_backoff_seconds: int
    maximum_excerpt_bytes: int
    raw_snapshot_retention_days: int
    rollup_retention_days: int
    enabled: bool | None | Unset = UNSET
    allow_pty_fallback: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        effective_enabled = self.effective_enabled

        defaults_revision = self.defaults_revision

        minimum_interval_seconds = self.minimum_interval_seconds

        effective_allow_pty_fallback = self.effective_allow_pty_fallback

        probe_timeout_seconds = self.probe_timeout_seconds

        maximum_concurrent_probes = self.maximum_concurrent_probes

        maximum_concurrent_probes_per_host = self.maximum_concurrent_probes_per_host

        maximum_backoff_seconds = self.maximum_backoff_seconds

        maximum_excerpt_bytes = self.maximum_excerpt_bytes

        raw_snapshot_retention_days = self.raw_snapshot_retention_days

        rollup_retention_days = self.rollup_retention_days

        enabled: bool | None | Unset
        if isinstance(self.enabled, Unset):
            enabled = UNSET
        else:
            enabled = self.enabled

        allow_pty_fallback: bool | None | Unset
        if isinstance(self.allow_pty_fallback, Unset):
            allow_pty_fallback = UNSET
        else:
            allow_pty_fallback = self.allow_pty_fallback

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EffectiveEnabled": effective_enabled,
                "DefaultsRevision": defaults_revision,
                "MinimumIntervalSeconds": minimum_interval_seconds,
                "EffectiveAllowPtyFallback": effective_allow_pty_fallback,
                "ProbeTimeoutSeconds": probe_timeout_seconds,
                "MaximumConcurrentProbes": maximum_concurrent_probes,
                "MaximumConcurrentProbesPerHost": maximum_concurrent_probes_per_host,
                "MaximumBackoffSeconds": maximum_backoff_seconds,
                "MaximumExcerptBytes": maximum_excerpt_bytes,
                "RawSnapshotRetentionDays": raw_snapshot_retention_days,
                "RollupRetentionDays": rollup_retention_days,
            }
        )
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if allow_pty_fallback is not UNSET:
            field_dict["AllowPtyFallback"] = allow_pty_fallback

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        effective_enabled = d.pop("EffectiveEnabled")

        defaults_revision = d.pop("DefaultsRevision")

        minimum_interval_seconds = d.pop("MinimumIntervalSeconds")

        effective_allow_pty_fallback = d.pop("EffectiveAllowPtyFallback")

        probe_timeout_seconds = d.pop("ProbeTimeoutSeconds")

        maximum_concurrent_probes = d.pop("MaximumConcurrentProbes")

        maximum_concurrent_probes_per_host = d.pop("MaximumConcurrentProbesPerHost")

        maximum_backoff_seconds = d.pop("MaximumBackoffSeconds")

        maximum_excerpt_bytes = d.pop("MaximumExcerptBytes")

        raw_snapshot_retention_days = d.pop("RawSnapshotRetentionDays")

        rollup_retention_days = d.pop("RollupRetentionDays")

        def _parse_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        enabled = _parse_enabled(d.pop("Enabled", UNSET))

        def _parse_allow_pty_fallback(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        allow_pty_fallback = _parse_allow_pty_fallback(d.pop("AllowPtyFallback", UNSET))

        usage_capture_settings = cls(
            effective_enabled=effective_enabled,
            defaults_revision=defaults_revision,
            minimum_interval_seconds=minimum_interval_seconds,
            effective_allow_pty_fallback=effective_allow_pty_fallback,
            probe_timeout_seconds=probe_timeout_seconds,
            maximum_concurrent_probes=maximum_concurrent_probes,
            maximum_concurrent_probes_per_host=maximum_concurrent_probes_per_host,
            maximum_backoff_seconds=maximum_backoff_seconds,
            maximum_excerpt_bytes=maximum_excerpt_bytes,
            raw_snapshot_retention_days=raw_snapshot_retention_days,
            rollup_retention_days=rollup_retention_days,
            enabled=enabled,
            allow_pty_fallback=allow_pty_fallback,
        )

        usage_capture_settings.additional_properties = d
        return usage_capture_settings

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
