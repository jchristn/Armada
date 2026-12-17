from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_status_timeline_entry import BlackBoxStatusTimelineEntry


T = TypeVar("T", bound="BlackBoxStatusChange")

_WIRE_NAMES = camel_names(
    "Timeline",
    "Before",
    "After",
    "ChangedUtc",
)


@_attrs_define
class BlackBoxStatusChange:
    """
    Attributes:
        timeline (list[BlackBoxStatusTimelineEntry]):
        before (None | str | Unset):
        after (None | str | Unset):
        changed_utc (datetime.datetime | None | Unset):
    """

    timeline: list[BlackBoxStatusTimelineEntry]
    before: None | str | Unset = UNSET
    after: None | str | Unset = UNSET
    changed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        timeline = []
        for timeline_item_data in self.timeline:
            timeline_item = timeline_item_data.to_dict()
            timeline.append(timeline_item)

        before: None | str | Unset
        if isinstance(self.before, Unset):
            before = UNSET
        else:
            before = self.before

        after: None | str | Unset
        if isinstance(self.after, Unset):
            after = UNSET
        else:
            after = self.after

        changed_utc: None | str | Unset
        if isinstance(self.changed_utc, Unset):
            changed_utc = UNSET
        elif isinstance(self.changed_utc, datetime.datetime):
            changed_utc = utc_text(self.changed_utc)
        else:
            changed_utc = self.changed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Timeline": timeline,
            }
        )
        if before is not UNSET:
            field_dict["Before"] = before
        if after is not UNSET:
            field_dict["After"] = after
        if changed_utc is not UNSET:
            field_dict["ChangedUtc"] = changed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_status_timeline_entry import BlackBoxStatusTimelineEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        timeline = []
        _timeline = d.pop("Timeline")
        for timeline_item_data in _timeline:
            timeline_item = BlackBoxStatusTimelineEntry.from_dict(timeline_item_data)

            timeline.append(timeline_item)

        def _parse_before(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        before = _parse_before(d.pop("Before", UNSET))

        def _parse_after(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        after = _parse_after(d.pop("After", UNSET))

        def _parse_changed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                changed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return changed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        changed_utc = _parse_changed_utc(d.pop("ChangedUtc", UNSET))

        black_box_status_change = cls(
            timeline=timeline,
            before=before,
            after=after,
            changed_utc=changed_utc,
        )

        black_box_status_change.additional_properties = d
        return black_box_status_change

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
