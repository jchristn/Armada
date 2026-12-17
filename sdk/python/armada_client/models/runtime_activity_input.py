from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_activity_kind_enum import RuntimeActivityKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RuntimeActivityInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "ToolName",
    "Description",
    "Detail",
    "Summary",
    "TimestampUtc",
)


@_attrs_define
class RuntimeActivityInput:
    """
    Attributes:
        kind (RuntimeActivityKindEnum | Unset):
        tool_name (None | str | Unset):
        description (None | str | Unset):
        detail (None | str | Unset):
        summary (str | Unset):
        timestamp_utc (datetime.datetime | Unset):
    """

    kind: RuntimeActivityKindEnum | Unset = UNSET
    tool_name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    detail: None | str | Unset = UNSET
    summary: str | Unset = UNSET
    timestamp_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        tool_name: None | str | Unset
        if isinstance(self.tool_name, Unset):
            tool_name = UNSET
        else:
            tool_name = self.tool_name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        summary = self.summary

        timestamp_utc: str | Unset = UNSET
        if not isinstance(self.timestamp_utc, Unset):
            timestamp_utc = utc_text(self.timestamp_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if tool_name is not UNSET:
            field_dict["ToolName"] = tool_name
        if description is not UNSET:
            field_dict["Description"] = description
        if detail is not UNSET:
            field_dict["Detail"] = detail
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if timestamp_utc is not UNSET:
            field_dict["TimestampUtc"] = timestamp_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: RuntimeActivityKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = RuntimeActivityKindEnum(_kind)

        def _parse_tool_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_name = _parse_tool_name(d.pop("ToolName", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        summary = d.pop("Summary", UNSET)

        _timestamp_utc = d.pop("TimestampUtc", UNSET)
        timestamp_utc: datetime.datetime | Unset
        if isinstance(_timestamp_utc, Unset):
            timestamp_utc = UNSET
        else:
            timestamp_utc = datetime.datetime.fromisoformat(_timestamp_utc)

        runtime_activity_input = cls(
            kind=kind,
            tool_name=tool_name,
            description=description,
            detail=detail,
            summary=summary,
            timestamp_utc=timestamp_utc,
        )

        runtime_activity_input.additional_properties = d
        return runtime_activity_input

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
