from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceOperationResult")

_WIRE_NAMES = camel_names(
    "Path",
    "Status",
    "NewPath",
)


@_attrs_define
class WorkspaceOperationResult:
    """
    Attributes:
        path (str):
        status (str):
        new_path (None | str | Unset):
    """

    path: str
    status: str
    new_path: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        status = self.status

        new_path: None | str | Unset
        if isinstance(self.new_path, Unset):
            new_path = UNSET
        else:
            new_path = self.new_path

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "Status": status,
            }
        )
        if new_path is not UNSET:
            field_dict["NewPath"] = new_path

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        status = d.pop("Status")

        def _parse_new_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        new_path = _parse_new_path(d.pop("NewPath", UNSET))

        workspace_operation_result = cls(
            path=path,
            status=status,
            new_path=new_path,
        )

        workspace_operation_result.additional_properties = d
        return workspace_operation_result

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
