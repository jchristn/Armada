from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_publisher_enum import ReleasePublisherEnum
from ..models.remote_protection_state_enum import RemoteProtectionStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RemoteProtection")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Branch",
    "BranchState",
    "TagPattern",
    "TagState",
    "TagCreationState",
    "Publisher",
    "ReadyToPublish",
    "Findings",
    "CheckedUtc",
    "Repository",
)


@_attrs_define
class RemoteProtection:
    """
    Attributes:
        vessel_id (str):
        branch (str):
        branch_state (RemoteProtectionStateEnum):
        tag_pattern (str):
        tag_state (RemoteProtectionStateEnum):
        tag_creation_state (RemoteProtectionStateEnum):
        publisher (ReleasePublisherEnum):
        ready_to_publish (bool):
        findings (list[str]):
        checked_utc (datetime.datetime):
        repository (None | str | Unset):
    """

    vessel_id: str
    branch: str
    branch_state: RemoteProtectionStateEnum
    tag_pattern: str
    tag_state: RemoteProtectionStateEnum
    tag_creation_state: RemoteProtectionStateEnum
    publisher: ReleasePublisherEnum
    ready_to_publish: bool
    findings: list[str]
    checked_utc: datetime.datetime
    repository: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        branch = self.branch

        branch_state = self.branch_state.value

        tag_pattern = self.tag_pattern

        tag_state = self.tag_state.value

        tag_creation_state = self.tag_creation_state.value

        publisher = self.publisher.value

        ready_to_publish = self.ready_to_publish

        findings = self.findings

        checked_utc = utc_text(self.checked_utc)

        repository: None | str | Unset
        if isinstance(self.repository, Unset):
            repository = UNSET
        else:
            repository = self.repository

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Branch": branch,
                "BranchState": branch_state,
                "TagPattern": tag_pattern,
                "TagState": tag_state,
                "TagCreationState": tag_creation_state,
                "Publisher": publisher,
                "ReadyToPublish": ready_to_publish,
                "Findings": findings,
                "CheckedUtc": checked_utc,
            }
        )
        if repository is not UNSET:
            field_dict["Repository"] = repository

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        branch = d.pop("Branch")

        branch_state = RemoteProtectionStateEnum(d.pop("BranchState"))

        tag_pattern = d.pop("TagPattern")

        tag_state = RemoteProtectionStateEnum(d.pop("TagState"))

        tag_creation_state = RemoteProtectionStateEnum(d.pop("TagCreationState"))

        publisher = ReleasePublisherEnum(d.pop("Publisher"))

        ready_to_publish = d.pop("ReadyToPublish")

        findings = cast(list[str], d.pop("Findings"))

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        def _parse_repository(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        repository = _parse_repository(d.pop("Repository", UNSET))

        remote_protection = cls(
            vessel_id=vessel_id,
            branch=branch,
            branch_state=branch_state,
            tag_pattern=tag_pattern,
            tag_state=tag_state,
            tag_creation_state=tag_creation_state,
            publisher=publisher,
            ready_to_publish=ready_to_publish,
            findings=findings,
            checked_utc=checked_utc,
            repository=repository,
        )

        remote_protection.additional_properties = d
        return remote_protection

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
