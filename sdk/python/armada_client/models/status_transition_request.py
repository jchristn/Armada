from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StatusTransitionRequest")

_WIRE_NAMES = camel_names(
    "Status",
    "TargetBranch",
)


@_attrs_define
class StatusTransitionRequest:
    """
    Attributes:
        status (str | Unset):
        target_branch (None | str | Unset):
    """

    status: str | Unset = UNSET
    target_branch: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        target_branch: None | str | Unset
        if isinstance(self.target_branch, Unset):
            target_branch = UNSET
        else:
            target_branch = self.target_branch

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if status is not UNSET:
            field_dict["Status"] = status
        if target_branch is not UNSET:
            field_dict["TargetBranch"] = target_branch

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status", UNSET)

        def _parse_target_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_branch = _parse_target_branch(d.pop("TargetBranch", UNSET))

        status_transition_request = cls(
            status=status,
            target_branch=target_branch,
        )

        status_transition_request.additional_properties = d
        return status_transition_request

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
