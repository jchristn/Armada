from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_retention_settings_input import BlackBoxRetentionSettingsInput
    from ..models.black_box_storage_settings_input import BlackBoxStorageSettingsInput
    from ..models.black_box_sweeper_settings_input import BlackBoxSweeperSettingsInput


T = TypeVar("T", bound="BlackBoxSettingsInput")

_WIRE_NAMES = camel_names(
    "Enabled",
    "CaptureTimeoutMs",
    "Storage",
    "Retention",
    "Sweeper",
    "SummaryEndpointId",
    "HotspotReservationThreshold",
    "SuccessRetentionDays",
    "NearbySuccessWindowHours",
    "InsightIntervalSeconds",
)


@_attrs_define
class BlackBoxSettingsInput:
    """
    Attributes:
        enabled (bool | Unset):
        capture_timeout_ms (int | Unset):
        storage (BlackBoxStorageSettingsInput | Unset):
        retention (BlackBoxRetentionSettingsInput | Unset):
        sweeper (BlackBoxSweeperSettingsInput | Unset):
        summary_endpoint_id (None | str | Unset):
        hotspot_reservation_threshold (int | Unset):
        success_retention_days (int | Unset):
        nearby_success_window_hours (int | Unset):
        insight_interval_seconds (int | Unset):
    """

    enabled: bool | Unset = UNSET
    capture_timeout_ms: int | Unset = UNSET
    storage: BlackBoxStorageSettingsInput | Unset = UNSET
    retention: BlackBoxRetentionSettingsInput | Unset = UNSET
    sweeper: BlackBoxSweeperSettingsInput | Unset = UNSET
    summary_endpoint_id: None | str | Unset = UNSET
    hotspot_reservation_threshold: int | Unset = UNSET
    success_retention_days: int | Unset = UNSET
    nearby_success_window_hours: int | Unset = UNSET
    insight_interval_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        capture_timeout_ms = self.capture_timeout_ms

        storage: dict[str, Any] | Unset = UNSET
        if not isinstance(self.storage, Unset):
            storage = self.storage.to_dict()

        retention: dict[str, Any] | Unset = UNSET
        if not isinstance(self.retention, Unset):
            retention = self.retention.to_dict()

        sweeper: dict[str, Any] | Unset = UNSET
        if not isinstance(self.sweeper, Unset):
            sweeper = self.sweeper.to_dict()

        summary_endpoint_id: None | str | Unset
        if isinstance(self.summary_endpoint_id, Unset):
            summary_endpoint_id = UNSET
        else:
            summary_endpoint_id = self.summary_endpoint_id

        hotspot_reservation_threshold = self.hotspot_reservation_threshold

        success_retention_days = self.success_retention_days

        nearby_success_window_hours = self.nearby_success_window_hours

        insight_interval_seconds = self.insight_interval_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if capture_timeout_ms is not UNSET:
            field_dict["CaptureTimeoutMs"] = capture_timeout_ms
        if storage is not UNSET:
            field_dict["Storage"] = storage
        if retention is not UNSET:
            field_dict["Retention"] = retention
        if sweeper is not UNSET:
            field_dict["Sweeper"] = sweeper
        if summary_endpoint_id is not UNSET:
            field_dict["SummaryEndpointId"] = summary_endpoint_id
        if hotspot_reservation_threshold is not UNSET:
            field_dict["HotspotReservationThreshold"] = hotspot_reservation_threshold
        if success_retention_days is not UNSET:
            field_dict["SuccessRetentionDays"] = success_retention_days
        if nearby_success_window_hours is not UNSET:
            field_dict["NearbySuccessWindowHours"] = nearby_success_window_hours
        if insight_interval_seconds is not UNSET:
            field_dict["InsightIntervalSeconds"] = insight_interval_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_retention_settings_input import BlackBoxRetentionSettingsInput  # noqa: PLC0415
        from ..models.black_box_storage_settings_input import BlackBoxStorageSettingsInput  # noqa: PLC0415
        from ..models.black_box_sweeper_settings_input import BlackBoxSweeperSettingsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled", UNSET)

        capture_timeout_ms = d.pop("CaptureTimeoutMs", UNSET)

        _storage = d.pop("Storage", UNSET)
        storage: BlackBoxStorageSettingsInput | Unset
        if isinstance(_storage, Unset):
            storage = UNSET
        else:
            storage = BlackBoxStorageSettingsInput.from_dict(_storage)

        _retention = d.pop("Retention", UNSET)
        retention: BlackBoxRetentionSettingsInput | Unset
        if isinstance(_retention, Unset):
            retention = UNSET
        else:
            retention = BlackBoxRetentionSettingsInput.from_dict(_retention)

        _sweeper = d.pop("Sweeper", UNSET)
        sweeper: BlackBoxSweeperSettingsInput | Unset
        if isinstance(_sweeper, Unset):
            sweeper = UNSET
        else:
            sweeper = BlackBoxSweeperSettingsInput.from_dict(_sweeper)

        def _parse_summary_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_endpoint_id = _parse_summary_endpoint_id(d.pop("SummaryEndpointId", UNSET))

        hotspot_reservation_threshold = d.pop("HotspotReservationThreshold", UNSET)

        success_retention_days = d.pop("SuccessRetentionDays", UNSET)

        nearby_success_window_hours = d.pop("NearbySuccessWindowHours", UNSET)

        insight_interval_seconds = d.pop("InsightIntervalSeconds", UNSET)

        black_box_settings_input = cls(
            enabled=enabled,
            capture_timeout_ms=capture_timeout_ms,
            storage=storage,
            retention=retention,
            sweeper=sweeper,
            summary_endpoint_id=summary_endpoint_id,
            hotspot_reservation_threshold=hotspot_reservation_threshold,
            success_retention_days=success_retention_days,
            nearby_success_window_hours=nearby_success_window_hours,
            insight_interval_seconds=insight_interval_seconds,
        )

        black_box_settings_input.additional_properties = d
        return black_box_settings_input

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
