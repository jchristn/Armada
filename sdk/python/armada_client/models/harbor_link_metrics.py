from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.harbor_link_segment import HarborLinkSegment
    from ..models.harbor_round_trip_bucket import HarborRoundTripBucket


T = TypeVar("T", bound="HarborLinkMetrics")

_WIRE_NAMES = camel_names(
    "Segments",
    "SegmentsCoalesced",
    "RawSegmentCount",
    "RoundTrip",
    "Disconnects",
    "ConnectedPercent",
    "ReconnectCount",
    "LastReconnectUtc",
    "RoundTripMedianMs",
)


@_attrs_define
class HarborLinkMetrics:
    """
    Attributes:
        segments (list[HarborLinkSegment]):
        segments_coalesced (bool):
        raw_segment_count (int):
        round_trip (list[HarborRoundTripBucket]):
        disconnects (int):
        connected_percent (float | None | Unset):
        reconnect_count (int | None | Unset):
        last_reconnect_utc (datetime.datetime | None | Unset):
        round_trip_median_ms (int | None | Unset):
    """

    segments: list[HarborLinkSegment]
    segments_coalesced: bool
    raw_segment_count: int
    round_trip: list[HarborRoundTripBucket]
    disconnects: int
    connected_percent: float | None | Unset = UNSET
    reconnect_count: int | None | Unset = UNSET
    last_reconnect_utc: datetime.datetime | None | Unset = UNSET
    round_trip_median_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        segments = []
        for segments_item_data in self.segments:
            segments_item = segments_item_data.to_dict()
            segments.append(segments_item)

        segments_coalesced = self.segments_coalesced

        raw_segment_count = self.raw_segment_count

        round_trip = []
        for round_trip_item_data in self.round_trip:
            round_trip_item = round_trip_item_data.to_dict()
            round_trip.append(round_trip_item)

        disconnects = self.disconnects

        connected_percent: float | None | Unset
        if isinstance(self.connected_percent, Unset):
            connected_percent = UNSET
        else:
            connected_percent = self.connected_percent

        reconnect_count: int | None | Unset
        if isinstance(self.reconnect_count, Unset):
            reconnect_count = UNSET
        else:
            reconnect_count = self.reconnect_count

        last_reconnect_utc: None | str | Unset
        if isinstance(self.last_reconnect_utc, Unset):
            last_reconnect_utc = UNSET
        elif isinstance(self.last_reconnect_utc, datetime.datetime):
            last_reconnect_utc = utc_text(self.last_reconnect_utc)
        else:
            last_reconnect_utc = self.last_reconnect_utc

        round_trip_median_ms: int | None | Unset
        if isinstance(self.round_trip_median_ms, Unset):
            round_trip_median_ms = UNSET
        else:
            round_trip_median_ms = self.round_trip_median_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Segments": segments,
                "SegmentsCoalesced": segments_coalesced,
                "RawSegmentCount": raw_segment_count,
                "RoundTrip": round_trip,
                "Disconnects": disconnects,
            }
        )
        if connected_percent is not UNSET:
            field_dict["ConnectedPercent"] = connected_percent
        if reconnect_count is not UNSET:
            field_dict["ReconnectCount"] = reconnect_count
        if last_reconnect_utc is not UNSET:
            field_dict["LastReconnectUtc"] = last_reconnect_utc
        if round_trip_median_ms is not UNSET:
            field_dict["RoundTripMedianMs"] = round_trip_median_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_link_segment import HarborLinkSegment  # noqa: PLC0415
        from ..models.harbor_round_trip_bucket import HarborRoundTripBucket  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        segments = []
        _segments = d.pop("Segments")
        for segments_item_data in _segments:
            segments_item = HarborLinkSegment.from_dict(segments_item_data)

            segments.append(segments_item)

        segments_coalesced = d.pop("SegmentsCoalesced")

        raw_segment_count = d.pop("RawSegmentCount")

        round_trip = []
        _round_trip = d.pop("RoundTrip")
        for round_trip_item_data in _round_trip:
            round_trip_item = HarborRoundTripBucket.from_dict(round_trip_item_data)

            round_trip.append(round_trip_item)

        disconnects = d.pop("Disconnects")

        def _parse_connected_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        connected_percent = _parse_connected_percent(d.pop("ConnectedPercent", UNSET))

        def _parse_reconnect_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        reconnect_count = _parse_reconnect_count(d.pop("ReconnectCount", UNSET))

        def _parse_last_reconnect_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_reconnect_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_reconnect_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_reconnect_utc = _parse_last_reconnect_utc(d.pop("LastReconnectUtc", UNSET))

        def _parse_round_trip_median_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        round_trip_median_ms = _parse_round_trip_median_ms(d.pop("RoundTripMedianMs", UNSET))

        harbor_link_metrics = cls(
            segments=segments,
            segments_coalesced=segments_coalesced,
            raw_segment_count=raw_segment_count,
            round_trip=round_trip,
            disconnects=disconnects,
            connected_percent=connected_percent,
            reconnect_count=reconnect_count,
            last_reconnect_utc=last_reconnect_utc,
            round_trip_median_ms=round_trip_median_ms,
        )

        harbor_link_metrics.additional_properties = d
        return harbor_link_metrics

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
