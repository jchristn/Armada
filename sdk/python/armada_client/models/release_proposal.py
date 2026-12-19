from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.version_bump_enum import VersionBumpEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.release_approval_line import ReleaseApprovalLine
    from ..models.release_change import ReleaseChange


T = TypeVar("T", bound="ReleaseProposal")

_WIRE_NAMES = camel_names(
    "Version",
    "Bump",
    "Reason",
    "CommitHash",
    "ChangeSetHash",
    "TotalChanges",
    "Alternatives",
    "Changes",
    "CurrentVersion",
    "PreviousTag",
)


@_attrs_define
class ReleaseProposal:
    """
    Attributes:
        version (str):
        bump (VersionBumpEnum):
        reason (str):
        commit_hash (str):
        change_set_hash (str):
        total_changes (int):
        alternatives (list[ReleaseApprovalLine]):
        changes (list[ReleaseChange]):
        current_version (None | str | Unset):
        previous_tag (None | str | Unset):
    """

    version: str
    bump: VersionBumpEnum
    reason: str
    commit_hash: str
    change_set_hash: str
    total_changes: int
    alternatives: list[ReleaseApprovalLine]
    changes: list[ReleaseChange]
    current_version: None | str | Unset = UNSET
    previous_tag: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        version = self.version

        bump = self.bump.value

        reason = self.reason

        commit_hash = self.commit_hash

        change_set_hash = self.change_set_hash

        total_changes = self.total_changes

        alternatives = []
        for alternatives_item_data in self.alternatives:
            alternatives_item = alternatives_item_data.to_dict()
            alternatives.append(alternatives_item)

        changes = []
        for changes_item_data in self.changes:
            changes_item = changes_item_data.to_dict()
            changes.append(changes_item)

        current_version: None | str | Unset
        if isinstance(self.current_version, Unset):
            current_version = UNSET
        else:
            current_version = self.current_version

        previous_tag: None | str | Unset
        if isinstance(self.previous_tag, Unset):
            previous_tag = UNSET
        else:
            previous_tag = self.previous_tag

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Version": version,
                "Bump": bump,
                "Reason": reason,
                "CommitHash": commit_hash,
                "ChangeSetHash": change_set_hash,
                "TotalChanges": total_changes,
                "Alternatives": alternatives,
                "Changes": changes,
            }
        )
        if current_version is not UNSET:
            field_dict["CurrentVersion"] = current_version
        if previous_tag is not UNSET:
            field_dict["PreviousTag"] = previous_tag

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_approval_line import ReleaseApprovalLine  # noqa: PLC0415
        from ..models.release_change import ReleaseChange  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        version = d.pop("Version")

        bump = VersionBumpEnum(d.pop("Bump"))

        reason = d.pop("Reason")

        commit_hash = d.pop("CommitHash")

        change_set_hash = d.pop("ChangeSetHash")

        total_changes = d.pop("TotalChanges")

        alternatives = []
        _alternatives = d.pop("Alternatives")
        for alternatives_item_data in _alternatives:
            alternatives_item = ReleaseApprovalLine.from_dict(alternatives_item_data)

            alternatives.append(alternatives_item)

        changes = []
        _changes = d.pop("Changes")
        for changes_item_data in _changes:
            changes_item = ReleaseChange.from_dict(changes_item_data)

            changes.append(changes_item)

        def _parse_current_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_version = _parse_current_version(d.pop("CurrentVersion", UNSET))

        def _parse_previous_tag(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_tag = _parse_previous_tag(d.pop("PreviousTag", UNSET))

        release_proposal = cls(
            version=version,
            bump=bump,
            reason=reason,
            commit_hash=commit_hash,
            change_set_hash=change_set_hash,
            total_changes=total_changes,
            alternatives=alternatives,
            changes=changes,
            current_version=current_version,
            previous_tag=previous_tag,
        )

        release_proposal.additional_properties = d
        return release_proposal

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
