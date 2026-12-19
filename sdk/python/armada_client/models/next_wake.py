from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.wake_source_enum import WakeSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="NextWake")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Frozen",
    "Triggers",
    "Channels",
    "Drafts",
    "Paused",
    "DueUtc",
    "Source",
    "StandingOrderId",
    "Title",
    "WakeId",
)


@_attrs_define
class NextWake:
    """
    Attributes:
        employee_id (str):
        frozen (bool):
        triggers (int):
        channels (int):
        drafts (int):
        paused (int):
        due_utc (datetime.datetime | None | Unset):
        source (None | Unset | WakeSourceEnum):
        standing_order_id (None | str | Unset):
        title (None | str | Unset):
        wake_id (None | str | Unset):
    """

    employee_id: str
    frozen: bool
    triggers: int
    channels: int
    drafts: int
    paused: int
    due_utc: datetime.datetime | None | Unset = UNSET
    source: None | Unset | WakeSourceEnum = UNSET
    standing_order_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    wake_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        frozen = self.frozen

        triggers = self.triggers

        channels = self.channels

        drafts = self.drafts

        paused = self.paused

        due_utc: None | str | Unset
        if isinstance(self.due_utc, Unset):
            due_utc = UNSET
        elif isinstance(self.due_utc, datetime.datetime):
            due_utc = utc_text(self.due_utc)
        else:
            due_utc = self.due_utc

        source: None | str | Unset
        if isinstance(self.source, Unset):
            source = UNSET
        elif isinstance(self.source, WakeSourceEnum):
            source = self.source.value
        else:
            source = self.source

        standing_order_id: None | str | Unset
        if isinstance(self.standing_order_id, Unset):
            standing_order_id = UNSET
        else:
            standing_order_id = self.standing_order_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        wake_id: None | str | Unset
        if isinstance(self.wake_id, Unset):
            wake_id = UNSET
        else:
            wake_id = self.wake_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Frozen": frozen,
                "Triggers": triggers,
                "Channels": channels,
                "Drafts": drafts,
                "Paused": paused,
            }
        )
        if due_utc is not UNSET:
            field_dict["DueUtc"] = due_utc
        if source is not UNSET:
            field_dict["Source"] = source
        if standing_order_id is not UNSET:
            field_dict["StandingOrderId"] = standing_order_id
        if title is not UNSET:
            field_dict["Title"] = title
        if wake_id is not UNSET:
            field_dict["WakeId"] = wake_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        frozen = d.pop("Frozen")

        triggers = d.pop("Triggers")

        channels = d.pop("Channels")

        drafts = d.pop("Drafts")

        paused = d.pop("Paused")

        def _parse_due_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                due_utc_type_0 = datetime.datetime.fromisoformat(data)

                return due_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        due_utc = _parse_due_utc(d.pop("DueUtc", UNSET))

        def _parse_source(data: object) -> None | Unset | WakeSourceEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                source_type_0 = WakeSourceEnum(data)

                return source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WakeSourceEnum, data)

        source = _parse_source(d.pop("Source", UNSET))

        def _parse_standing_order_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        standing_order_id = _parse_standing_order_id(d.pop("StandingOrderId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_wake_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        wake_id = _parse_wake_id(d.pop("WakeId", UNSET))

        next_wake = cls(
            employee_id=employee_id,
            frozen=frozen,
            triggers=triggers,
            channels=channels,
            drafts=drafts,
            paused=paused,
            due_utc=due_utc,
            source=source,
            standing_order_id=standing_order_id,
            title=title,
            wake_id=wake_id,
        )

        next_wake.additional_properties = d
        return next_wake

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
