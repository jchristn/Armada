from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseVersionProposalRequest")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "Version",
    "Reason",
)


@_attrs_define
class ReleaseVersionProposalRequest:
    """
    Attributes:
        release_id (str | Unset):
        version (str | Unset):
        reason (str | Unset):
    """

    release_id: str | Unset = UNSET
    version: str | Unset = UNSET
    reason: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id = self.release_id

        version = self.version

        reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if version is not UNSET:
            field_dict["Version"] = version
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        release_id = d.pop("ReleaseId", UNSET)

        version = d.pop("Version", UNSET)

        reason = d.pop("Reason", UNSET)

        release_version_proposal_request = cls(
            release_id=release_id,
            version=version,
            reason=reason,
        )

        release_version_proposal_request.additional_properties = d
        return release_version_proposal_request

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
