from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceSaveRequest")

_WIRE_NAMES = camel_names(
    "Path",
    "Content",
    "ExpectedHash",
)


@_attrs_define
class WorkspaceSaveRequest:
    """
    Attributes:
        path (str | Unset):
        content (str | Unset):
        expected_hash (None | str | Unset):
    """

    path: str | Unset = UNSET
    content: str | Unset = UNSET
    expected_hash: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        content = self.content

        expected_hash: None | str | Unset
        if isinstance(self.expected_hash, Unset):
            expected_hash = UNSET
        else:
            expected_hash = self.expected_hash

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if path is not UNSET:
            field_dict["Path"] = path
        if content is not UNSET:
            field_dict["Content"] = content
        if expected_hash is not UNSET:
            field_dict["ExpectedHash"] = expected_hash

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path", UNSET)

        content = d.pop("Content", UNSET)

        def _parse_expected_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected_hash = _parse_expected_hash(d.pop("ExpectedHash", UNSET))

        workspace_save_request = cls(
            path=path,
            content=content,
            expected_hash=expected_hash,
        )

        workspace_save_request.additional_properties = d
        return workspace_save_request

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
