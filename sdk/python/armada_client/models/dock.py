from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.dock_state_enum import DockStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Dock")

_WIRE_NAMES = camel_names(
    "Id",
    "VesselId",
    "Active",
    "State",
    "ReclaimAttempts",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "CaptainId",
    "HarborId",
    "WorktreePath",
    "RepositoryPath",
    "CheckoutPath",
    "BranchName",
    "LeaseExpiresUtc",
    "OwnerToken",
    "GitAnchorsJson",
    "ReclaimRequestedUtc",
    "ReclaimReason",
    "ReclaimLastError",
)


@_attrs_define
class Dock:
    """
    Attributes:
        id (str):
        vessel_id (str):
        active (bool):
        state (DockStateEnum):
        reclaim_attempts (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        captain_id (None | str | Unset):
        harbor_id (None | str | Unset):
        worktree_path (None | str | Unset):
        repository_path (None | str | Unset):
        checkout_path (None | str | Unset):
        branch_name (None | str | Unset):
        lease_expires_utc (datetime.datetime | None | Unset):
        owner_token (None | str | Unset):
        git_anchors_json (None | str | Unset):
        reclaim_requested_utc (datetime.datetime | None | Unset):
        reclaim_reason (None | str | Unset):
        reclaim_last_error (None | str | Unset):
    """

    id: str
    vessel_id: str
    active: bool
    state: DockStateEnum
    reclaim_attempts: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    worktree_path: None | str | Unset = UNSET
    repository_path: None | str | Unset = UNSET
    checkout_path: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    lease_expires_utc: datetime.datetime | None | Unset = UNSET
    owner_token: None | str | Unset = UNSET
    git_anchors_json: None | str | Unset = UNSET
    reclaim_requested_utc: datetime.datetime | None | Unset = UNSET
    reclaim_reason: None | str | Unset = UNSET
    reclaim_last_error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        vessel_id = self.vessel_id

        active = self.active

        state = self.state.value

        reclaim_attempts = self.reclaim_attempts

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        worktree_path: None | str | Unset
        if isinstance(self.worktree_path, Unset):
            worktree_path = UNSET
        else:
            worktree_path = self.worktree_path

        repository_path: None | str | Unset
        if isinstance(self.repository_path, Unset):
            repository_path = UNSET
        else:
            repository_path = self.repository_path

        checkout_path: None | str | Unset
        if isinstance(self.checkout_path, Unset):
            checkout_path = UNSET
        else:
            checkout_path = self.checkout_path

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        lease_expires_utc: None | str | Unset
        if isinstance(self.lease_expires_utc, Unset):
            lease_expires_utc = UNSET
        elif isinstance(self.lease_expires_utc, datetime.datetime):
            lease_expires_utc = utc_text(self.lease_expires_utc)
        else:
            lease_expires_utc = self.lease_expires_utc

        owner_token: None | str | Unset
        if isinstance(self.owner_token, Unset):
            owner_token = UNSET
        else:
            owner_token = self.owner_token

        git_anchors_json: None | str | Unset
        if isinstance(self.git_anchors_json, Unset):
            git_anchors_json = UNSET
        else:
            git_anchors_json = self.git_anchors_json

        reclaim_requested_utc: None | str | Unset
        if isinstance(self.reclaim_requested_utc, Unset):
            reclaim_requested_utc = UNSET
        elif isinstance(self.reclaim_requested_utc, datetime.datetime):
            reclaim_requested_utc = utc_text(self.reclaim_requested_utc)
        else:
            reclaim_requested_utc = self.reclaim_requested_utc

        reclaim_reason: None | str | Unset
        if isinstance(self.reclaim_reason, Unset):
            reclaim_reason = UNSET
        else:
            reclaim_reason = self.reclaim_reason

        reclaim_last_error: None | str | Unset
        if isinstance(self.reclaim_last_error, Unset):
            reclaim_last_error = UNSET
        else:
            reclaim_last_error = self.reclaim_last_error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "VesselId": vessel_id,
                "Active": active,
                "State": state,
                "ReclaimAttempts": reclaim_attempts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if worktree_path is not UNSET:
            field_dict["WorktreePath"] = worktree_path
        if repository_path is not UNSET:
            field_dict["RepositoryPath"] = repository_path
        if checkout_path is not UNSET:
            field_dict["CheckoutPath"] = checkout_path
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if lease_expires_utc is not UNSET:
            field_dict["LeaseExpiresUtc"] = lease_expires_utc
        if owner_token is not UNSET:
            field_dict["OwnerToken"] = owner_token
        if git_anchors_json is not UNSET:
            field_dict["GitAnchorsJson"] = git_anchors_json
        if reclaim_requested_utc is not UNSET:
            field_dict["ReclaimRequestedUtc"] = reclaim_requested_utc
        if reclaim_reason is not UNSET:
            field_dict["ReclaimReason"] = reclaim_reason
        if reclaim_last_error is not UNSET:
            field_dict["ReclaimLastError"] = reclaim_last_error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        vessel_id = d.pop("VesselId")

        active = d.pop("Active")

        state = DockStateEnum(d.pop("State"))

        reclaim_attempts = d.pop("ReclaimAttempts")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_worktree_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        worktree_path = _parse_worktree_path(d.pop("WorktreePath", UNSET))

        def _parse_repository_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        repository_path = _parse_repository_path(d.pop("RepositoryPath", UNSET))

        def _parse_checkout_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        checkout_path = _parse_checkout_path(d.pop("CheckoutPath", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_lease_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                lease_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return lease_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        lease_expires_utc = _parse_lease_expires_utc(d.pop("LeaseExpiresUtc", UNSET))

        def _parse_owner_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_token = _parse_owner_token(d.pop("OwnerToken", UNSET))

        def _parse_git_anchors_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        git_anchors_json = _parse_git_anchors_json(d.pop("GitAnchorsJson", UNSET))

        def _parse_reclaim_requested_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reclaim_requested_utc_type_0 = datetime.datetime.fromisoformat(data)

                return reclaim_requested_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        reclaim_requested_utc = _parse_reclaim_requested_utc(d.pop("ReclaimRequestedUtc", UNSET))

        def _parse_reclaim_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reclaim_reason = _parse_reclaim_reason(d.pop("ReclaimReason", UNSET))

        def _parse_reclaim_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reclaim_last_error = _parse_reclaim_last_error(d.pop("ReclaimLastError", UNSET))

        dock = cls(
            id=id,
            vessel_id=vessel_id,
            active=active,
            state=state,
            reclaim_attempts=reclaim_attempts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            worktree_path=worktree_path,
            repository_path=repository_path,
            checkout_path=checkout_path,
            branch_name=branch_name,
            lease_expires_utc=lease_expires_utc,
            owner_token=owner_token,
            git_anchors_json=git_anchors_json,
            reclaim_requested_utc=reclaim_requested_utc,
            reclaim_reason=reclaim_reason,
            reclaim_last_error=reclaim_last_error,
        )

        dock.additional_properties = d
        return dock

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
