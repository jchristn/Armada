from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_retention_settings import BlackBoxRetentionSettings
    from ..models.black_box_storage_settings import BlackBoxStorageSettings
    from ..models.black_box_sweeper_settings import BlackBoxSweeperSettings


T = TypeVar("T", bound="BlackBoxSettings")

_WIRE_NAMES = camel_names(
    "Enabled",
    "CaptureTimeoutMs",
    "Storage",
    "Retention",
    "Sweeper",
    "HotspotReservationThreshold",
    "SuccessRetentionDays",
    "NearbySuccessWindowHours",
    "InsightIntervalSeconds",
    "SummaryEndpointId",
)


@_attrs_define
class BlackBoxSettings:
    """
    Attributes:
        enabled (bool):
        capture_timeout_ms (int):
        storage (BlackBoxStorageSettings):
        retention (BlackBoxRetentionSettings):
        sweeper (BlackBoxSweeperSettings):
        hotspot_reservation_threshold (int):
        success_retention_days (int):
        nearby_success_window_hours (int):
        insight_interval_seconds (int):
        summary_endpoint_id (None | str | Unset):
    """

    enabled: bool
    capture_timeout_ms: int
    storage: BlackBoxStorageSettings
    retention: BlackBoxRetentionSettings
    sweeper: BlackBoxSweeperSettings
    hotspot_reservation_threshold: int
    success_retention_days: int
    nearby_success_window_hours: int
    insight_interval_seconds: int
    summary_endpoint_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        capture_timeout_ms = self.capture_timeout_ms

        storage = self.storage.to_dict()

        retention = self.retention.to_dict()

        sweeper = self.sweeper.to_dict()

        hotspot_reservation_threshold = self.hotspot_reservation_threshold

        success_retention_days = self.success_retention_days

        nearby_success_window_hours = self.nearby_success_window_hours

        insight_interval_seconds = self.insight_interval_seconds

        summary_endpoint_id: None | str | Unset
        if isinstance(self.summary_endpoint_id, Unset):
            summary_endpoint_id = UNSET
        else:
            summary_endpoint_id = self.summary_endpoint_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Enabled": enabled,
                "CaptureTimeoutMs": capture_timeout_ms,
                "Storage": storage,
                "Retention": retention,
                "Sweeper": sweeper,
                "HotspotReservationThreshold": hotspot_reservation_threshold,
                "SuccessRetentionDays": success_retention_days,
                "NearbySuccessWindowHours": nearby_success_window_hours,
                "InsightIntervalSeconds": insight_interval_seconds,
            }
        )
        if summary_endpoint_id is not UNSET:
            field_dict["SummaryEndpointId"] = summary_endpoint_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_retention_settings import BlackBoxRetentionSettings  # noqa: PLC0415
        from ..models.black_box_storage_settings import BlackBoxStorageSettings  # noqa: PLC0415
        from ..models.black_box_sweeper_settings import BlackBoxSweeperSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled")

        capture_timeout_ms = d.pop("CaptureTimeoutMs")

        storage = BlackBoxStorageSettings.from_dict(d.pop("Storage"))

        retention = BlackBoxRetentionSettings.from_dict(d.pop("Retention"))

        sweeper = BlackBoxSweeperSettings.from_dict(d.pop("Sweeper"))

        hotspot_reservation_threshold = d.pop("HotspotReservationThreshold")

        success_retention_days = d.pop("SuccessRetentionDays")

        nearby_success_window_hours = d.pop("NearbySuccessWindowHours")

        insight_interval_seconds = d.pop("InsightIntervalSeconds")

        def _parse_summary_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_endpoint_id = _parse_summary_endpoint_id(d.pop("SummaryEndpointId", UNSET))

        black_box_settings = cls(
            enabled=enabled,
            capture_timeout_ms=capture_timeout_ms,
            storage=storage,
            retention=retention,
            sweeper=sweeper,
            hotspot_reservation_threshold=hotspot_reservation_threshold,
            success_retention_days=success_retention_days,
            nearby_success_window_hours=nearby_success_window_hours,
            insight_interval_seconds=insight_interval_seconds,
            summary_endpoint_id=summary_endpoint_id,
        )

        black_box_settings.additional_properties = d
        return black_box_settings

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
