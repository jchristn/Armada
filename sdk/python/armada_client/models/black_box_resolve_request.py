from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxResolveRequest")

_WIRE_NAMES = camel_names(
    "Resolution",
    "Note",
    "Link",
)


@_attrs_define
class BlackBoxResolveRequest:
    """
    Attributes:
        resolution (BlackBoxResolutionEnum | Unset):
        note (None | str | Unset):
        link (None | str | Unset):
    """

    resolution: BlackBoxResolutionEnum | Unset = UNSET
    note: None | str | Unset = UNSET
    link: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        resolution: str | Unset = UNSET
        if not isinstance(self.resolution, Unset):
            resolution = self.resolution.value

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        link: None | str | Unset
        if isinstance(self.link, Unset):
            link = UNSET
        else:
            link = self.link

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if resolution is not UNSET:
            field_dict["Resolution"] = resolution
        if note is not UNSET:
            field_dict["Note"] = note
        if link is not UNSET:
            field_dict["Link"] = link

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _resolution = d.pop("Resolution", UNSET)
        resolution: BlackBoxResolutionEnum | Unset
        if isinstance(_resolution, Unset):
            resolution = UNSET
        else:
            resolution = BlackBoxResolutionEnum(_resolution)

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_link(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        link = _parse_link(d.pop("Link", UNSET))

        black_box_resolve_request = cls(
            resolution=resolution,
            note=note,
            link=link,
        )

        black_box_resolve_request.additional_properties = d
        return black_box_resolve_request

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
