from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_timeline_item import BlackBoxTimelineItem
    from ..models.black_box_timeline_source_count import BlackBoxTimelineSourceCount


T = TypeVar("T", bound="BlackBoxTimelinePage")

_WIRE_NAMES = camel_names(
    "EntryId",
    "Sources",
    "Truncated",
    "Success",
    "TotalRecords",
    "Objects",
    "TotalMs",
    "WindowStartUtc",
    "WindowEndUtc",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class BlackBoxTimelinePage:
    """
    Attributes:
        entry_id (str):
        sources (list[BlackBoxTimelineSourceCount]):
        truncated (bool):
        success (bool):
        total_records (int):
        objects (list[BlackBoxTimelineItem]):
        total_ms (float):
        window_start_utc (datetime.datetime | None | Unset):
        window_end_utc (datetime.datetime | None | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    entry_id: str
    sources: list[BlackBoxTimelineSourceCount]
    truncated: bool
    success: bool
    total_records: int
    objects: list[BlackBoxTimelineItem]
    total_ms: float
    window_start_utc: datetime.datetime | None | Unset = UNSET
    window_end_utc: datetime.datetime | None | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        entry_id = self.entry_id

        sources = []
        for sources_item_data in self.sources:
            sources_item = sources_item_data.to_dict()
            sources.append(sources_item)

        truncated = self.truncated

        success = self.success

        total_records = self.total_records

        objects = []
        for objects_item_data in self.objects:
            objects_item = objects_item_data.to_dict()
            objects.append(objects_item)

        total_ms = self.total_ms

        window_start_utc: None | str | Unset
        if isinstance(self.window_start_utc, Unset):
            window_start_utc = UNSET
        elif isinstance(self.window_start_utc, datetime.datetime):
            window_start_utc = utc_text(self.window_start_utc)
        else:
            window_start_utc = self.window_start_utc

        window_end_utc: None | str | Unset
        if isinstance(self.window_end_utc, Unset):
            window_end_utc = UNSET
        elif isinstance(self.window_end_utc, datetime.datetime):
            window_end_utc = utc_text(self.window_end_utc)
        else:
            window_end_utc = self.window_end_utc

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "Sources": sources,
                "Truncated": truncated,
                "Success": success,
                "TotalRecords": total_records,
                "Objects": objects,
                "TotalMs": total_ms,
            }
        )
        if window_start_utc is not UNSET:
            field_dict["WindowStartUtc"] = window_start_utc
        if window_end_utc is not UNSET:
            field_dict["WindowEndUtc"] = window_end_utc
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_timeline_item import BlackBoxTimelineItem  # noqa: PLC0415
        from ..models.black_box_timeline_source_count import BlackBoxTimelineSourceCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        sources = []
        _sources = d.pop("Sources")
        for sources_item_data in _sources:
            sources_item = BlackBoxTimelineSourceCount.from_dict(sources_item_data)

            sources.append(sources_item)

        truncated = d.pop("Truncated")

        success = d.pop("Success")

        total_records = d.pop("TotalRecords")

        objects = []
        _objects = d.pop("Objects")
        for objects_item_data in _objects:
            objects_item = BlackBoxTimelineItem.from_dict(objects_item_data)

            objects.append(objects_item)

        total_ms = d.pop("TotalMs")

        def _parse_window_start_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                window_start_utc_type_0 = datetime.datetime.fromisoformat(data)

                return window_start_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        window_start_utc = _parse_window_start_utc(d.pop("WindowStartUtc", UNSET))

        def _parse_window_end_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                window_end_utc_type_0 = datetime.datetime.fromisoformat(data)

                return window_end_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        window_end_utc = _parse_window_end_utc(d.pop("WindowEndUtc", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        black_box_timeline_page = cls(
            entry_id=entry_id,
            sources=sources,
            truncated=truncated,
            success=success,
            total_records=total_records,
            objects=objects,
            total_ms=total_ms,
            window_start_utc=window_start_utc,
            window_end_utc=window_end_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        black_box_timeline_page.additional_properties = d
        return black_box_timeline_page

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
