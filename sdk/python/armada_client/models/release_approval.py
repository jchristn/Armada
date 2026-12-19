from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_approval_kind_enum import ReleaseApprovalKindEnum
from ..models.release_approval_state_enum import ReleaseApprovalStateEnum
from ..models.version_bump_enum import VersionBumpEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.release_approval_line import ReleaseApprovalLine


T = TypeVar("T", bound="ReleaseApproval")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ReleaseId",
    "Kind",
    "State",
    "FirstRelease",
    "CreatedUtc",
    "LastUpdateUtc",
    "Lines",
    "VesselId",
    "LineageId",
    "CurrentVersion",
    "ProposedVersion",
    "ProposedBump",
    "Reason",
    "CommitHash",
    "ChangeSetHash",
    "PermanenceNote",
    "RequestedByUserId",
    "RequestedByEmployeeId",
    "ApprovedVersion",
    "AnsweredByUserId",
    "AnsweredUtc",
    "Comment",
)


@_attrs_define
class ReleaseApproval:
    """
    Attributes:
        id (str):
        tenant_id (str):
        release_id (str):
        kind (ReleaseApprovalKindEnum):
        state (ReleaseApprovalStateEnum):
        first_release (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        lines (list[ReleaseApprovalLine]):
        vessel_id (None | str | Unset):
        lineage_id (None | str | Unset):
        current_version (None | str | Unset):
        proposed_version (None | str | Unset):
        proposed_bump (None | Unset | VersionBumpEnum):
        reason (None | str | Unset):
        commit_hash (None | str | Unset):
        change_set_hash (None | str | Unset):
        permanence_note (None | str | Unset):
        requested_by_user_id (None | str | Unset):
        requested_by_employee_id (None | str | Unset):
        approved_version (None | str | Unset):
        answered_by_user_id (None | str | Unset):
        answered_utc (datetime.datetime | None | Unset):
        comment (None | str | Unset):
    """

    id: str
    tenant_id: str
    release_id: str
    kind: ReleaseApprovalKindEnum
    state: ReleaseApprovalStateEnum
    first_release: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    lines: list[ReleaseApprovalLine]
    vessel_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    current_version: None | str | Unset = UNSET
    proposed_version: None | str | Unset = UNSET
    proposed_bump: None | Unset | VersionBumpEnum = UNSET
    reason: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    change_set_hash: None | str | Unset = UNSET
    permanence_note: None | str | Unset = UNSET
    requested_by_user_id: None | str | Unset = UNSET
    requested_by_employee_id: None | str | Unset = UNSET
    approved_version: None | str | Unset = UNSET
    answered_by_user_id: None | str | Unset = UNSET
    answered_utc: datetime.datetime | None | Unset = UNSET
    comment: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        release_id = self.release_id

        kind = self.kind.value

        state = self.state.value

        first_release = self.first_release

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        lines = []
        for lines_item_data in self.lines:
            lines_item = lines_item_data.to_dict()
            lines.append(lines_item)

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        current_version: None | str | Unset
        if isinstance(self.current_version, Unset):
            current_version = UNSET
        else:
            current_version = self.current_version

        proposed_version: None | str | Unset
        if isinstance(self.proposed_version, Unset):
            proposed_version = UNSET
        else:
            proposed_version = self.proposed_version

        proposed_bump: None | str | Unset
        if isinstance(self.proposed_bump, Unset):
            proposed_bump = UNSET
        elif isinstance(self.proposed_bump, VersionBumpEnum):
            proposed_bump = self.proposed_bump.value
        else:
            proposed_bump = self.proposed_bump

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        change_set_hash: None | str | Unset
        if isinstance(self.change_set_hash, Unset):
            change_set_hash = UNSET
        else:
            change_set_hash = self.change_set_hash

        permanence_note: None | str | Unset
        if isinstance(self.permanence_note, Unset):
            permanence_note = UNSET
        else:
            permanence_note = self.permanence_note

        requested_by_user_id: None | str | Unset
        if isinstance(self.requested_by_user_id, Unset):
            requested_by_user_id = UNSET
        else:
            requested_by_user_id = self.requested_by_user_id

        requested_by_employee_id: None | str | Unset
        if isinstance(self.requested_by_employee_id, Unset):
            requested_by_employee_id = UNSET
        else:
            requested_by_employee_id = self.requested_by_employee_id

        approved_version: None | str | Unset
        if isinstance(self.approved_version, Unset):
            approved_version = UNSET
        else:
            approved_version = self.approved_version

        answered_by_user_id: None | str | Unset
        if isinstance(self.answered_by_user_id, Unset):
            answered_by_user_id = UNSET
        else:
            answered_by_user_id = self.answered_by_user_id

        answered_utc: None | str | Unset
        if isinstance(self.answered_utc, Unset):
            answered_utc = UNSET
        elif isinstance(self.answered_utc, datetime.datetime):
            answered_utc = utc_text(self.answered_utc)
        else:
            answered_utc = self.answered_utc

        comment: None | str | Unset
        if isinstance(self.comment, Unset):
            comment = UNSET
        else:
            comment = self.comment

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "ReleaseId": release_id,
                "Kind": kind,
                "State": state,
                "FirstRelease": first_release,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Lines": lines,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if current_version is not UNSET:
            field_dict["CurrentVersion"] = current_version
        if proposed_version is not UNSET:
            field_dict["ProposedVersion"] = proposed_version
        if proposed_bump is not UNSET:
            field_dict["ProposedBump"] = proposed_bump
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if change_set_hash is not UNSET:
            field_dict["ChangeSetHash"] = change_set_hash
        if permanence_note is not UNSET:
            field_dict["PermanenceNote"] = permanence_note
        if requested_by_user_id is not UNSET:
            field_dict["RequestedByUserId"] = requested_by_user_id
        if requested_by_employee_id is not UNSET:
            field_dict["RequestedByEmployeeId"] = requested_by_employee_id
        if approved_version is not UNSET:
            field_dict["ApprovedVersion"] = approved_version
        if answered_by_user_id is not UNSET:
            field_dict["AnsweredByUserId"] = answered_by_user_id
        if answered_utc is not UNSET:
            field_dict["AnsweredUtc"] = answered_utc
        if comment is not UNSET:
            field_dict["Comment"] = comment

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_approval_line import ReleaseApprovalLine  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        release_id = d.pop("ReleaseId")

        kind = ReleaseApprovalKindEnum(d.pop("Kind"))

        state = ReleaseApprovalStateEnum(d.pop("State"))

        first_release = d.pop("FirstRelease")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        lines = []
        _lines = d.pop("Lines")
        for lines_item_data in _lines:
            lines_item = ReleaseApprovalLine.from_dict(lines_item_data)

            lines.append(lines_item)

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_current_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_version = _parse_current_version(d.pop("CurrentVersion", UNSET))

        def _parse_proposed_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposed_version = _parse_proposed_version(d.pop("ProposedVersion", UNSET))

        def _parse_proposed_bump(data: object) -> None | Unset | VersionBumpEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                proposed_bump_type_0 = VersionBumpEnum(data)

                return proposed_bump_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VersionBumpEnum, data)

        proposed_bump = _parse_proposed_bump(d.pop("ProposedBump", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_change_set_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        change_set_hash = _parse_change_set_hash(d.pop("ChangeSetHash", UNSET))

        def _parse_permanence_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        permanence_note = _parse_permanence_note(d.pop("PermanenceNote", UNSET))

        def _parse_requested_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_user_id = _parse_requested_by_user_id(d.pop("RequestedByUserId", UNSET))

        def _parse_requested_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_employee_id = _parse_requested_by_employee_id(d.pop("RequestedByEmployeeId", UNSET))

        def _parse_approved_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approved_version = _parse_approved_version(d.pop("ApprovedVersion", UNSET))

        def _parse_answered_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_user_id = _parse_answered_by_user_id(d.pop("AnsweredByUserId", UNSET))

        def _parse_answered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                answered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return answered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        answered_utc = _parse_answered_utc(d.pop("AnsweredUtc", UNSET))

        def _parse_comment(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        comment = _parse_comment(d.pop("Comment", UNSET))

        release_approval = cls(
            id=id,
            tenant_id=tenant_id,
            release_id=release_id,
            kind=kind,
            state=state,
            first_release=first_release,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            lines=lines,
            vessel_id=vessel_id,
            lineage_id=lineage_id,
            current_version=current_version,
            proposed_version=proposed_version,
            proposed_bump=proposed_bump,
            reason=reason,
            commit_hash=commit_hash,
            change_set_hash=change_set_hash,
            permanence_note=permanence_note,
            requested_by_user_id=requested_by_user_id,
            requested_by_employee_id=requested_by_employee_id,
            approved_version=approved_version,
            answered_by_user_id=answered_by_user_id,
            answered_utc=answered_utc,
            comment=comment,
        )

        release_approval.additional_properties = d
        return release_approval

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
