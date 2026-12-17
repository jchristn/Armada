from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.merge_status_enum import MergeStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MergeEntryInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "MissionId",
    "VesselId",
    "BranchName",
    "TargetBranch",
    "Status",
    "Priority",
    "BatchId",
    "TestCommand",
    "TestOutput",
    "TestExitCode",
    "CreatedUtc",
    "LastUpdateUtc",
    "TestStartedUtc",
    "RetryCount",
    "LeaseExpiresUtc",
    "CompletedUtc",
)


@_attrs_define
class MergeEntryInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        mission_id (None | str | Unset):
        vessel_id (None | str | Unset):
        branch_name (str | Unset):
        target_branch (str | Unset):
        status (MergeStatusEnum | Unset):
        priority (int | Unset):
        batch_id (None | str | Unset):
        test_command (None | str | Unset):
        test_output (None | str | Unset):
        test_exit_code (int | None | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
        test_started_utc (datetime.datetime | None | Unset):
        retry_count (int | Unset):
        lease_expires_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    branch_name: str | Unset = UNSET
    target_branch: str | Unset = UNSET
    status: MergeStatusEnum | Unset = UNSET
    priority: int | Unset = UNSET
    batch_id: None | str | Unset = UNSET
    test_command: None | str | Unset = UNSET
    test_output: None | str | Unset = UNSET
    test_exit_code: int | None | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    test_started_utc: datetime.datetime | None | Unset = UNSET
    retry_count: int | Unset = UNSET
    lease_expires_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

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

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        branch_name = self.branch_name

        target_branch = self.target_branch

        status: str | Unset = UNSET
        if not isinstance(self.status, Unset):
            status = self.status.value

        priority = self.priority

        batch_id: None | str | Unset
        if isinstance(self.batch_id, Unset):
            batch_id = UNSET
        else:
            batch_id = self.batch_id

        test_command: None | str | Unset
        if isinstance(self.test_command, Unset):
            test_command = UNSET
        else:
            test_command = self.test_command

        test_output: None | str | Unset
        if isinstance(self.test_output, Unset):
            test_output = UNSET
        else:
            test_output = self.test_output

        test_exit_code: int | None | Unset
        if isinstance(self.test_exit_code, Unset):
            test_exit_code = UNSET
        else:
            test_exit_code = self.test_exit_code

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        test_started_utc: None | str | Unset
        if isinstance(self.test_started_utc, Unset):
            test_started_utc = UNSET
        elif isinstance(self.test_started_utc, datetime.datetime):
            test_started_utc = utc_text(self.test_started_utc)
        else:
            test_started_utc = self.test_started_utc

        retry_count = self.retry_count

        lease_expires_utc: None | str | Unset
        if isinstance(self.lease_expires_utc, Unset):
            lease_expires_utc = UNSET
        elif isinstance(self.lease_expires_utc, datetime.datetime):
            lease_expires_utc = utc_text(self.lease_expires_utc)
        else:
            lease_expires_utc = self.lease_expires_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if target_branch is not UNSET:
            field_dict["TargetBranch"] = target_branch
        if status is not UNSET:
            field_dict["Status"] = status
        if priority is not UNSET:
            field_dict["Priority"] = priority
        if batch_id is not UNSET:
            field_dict["BatchId"] = batch_id
        if test_command is not UNSET:
            field_dict["TestCommand"] = test_command
        if test_output is not UNSET:
            field_dict["TestOutput"] = test_output
        if test_exit_code is not UNSET:
            field_dict["TestExitCode"] = test_exit_code
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc
        if test_started_utc is not UNSET:
            field_dict["TestStartedUtc"] = test_started_utc
        if retry_count is not UNSET:
            field_dict["RetryCount"] = retry_count
        if lease_expires_utc is not UNSET:
            field_dict["LeaseExpiresUtc"] = lease_expires_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        branch_name = d.pop("BranchName", UNSET)

        target_branch = d.pop("TargetBranch", UNSET)

        _status = d.pop("Status", UNSET)
        status: MergeStatusEnum | Unset
        if isinstance(_status, Unset):
            status = UNSET
        else:
            status = MergeStatusEnum(_status)

        priority = d.pop("Priority", UNSET)

        def _parse_batch_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        batch_id = _parse_batch_id(d.pop("BatchId", UNSET))

        def _parse_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        test_command = _parse_test_command(d.pop("TestCommand", UNSET))

        def _parse_test_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        test_output = _parse_test_output(d.pop("TestOutput", UNSET))

        def _parse_test_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        test_exit_code = _parse_test_exit_code(d.pop("TestExitCode", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        def _parse_test_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                test_started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return test_started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        test_started_utc = _parse_test_started_utc(d.pop("TestStartedUtc", UNSET))

        retry_count = d.pop("RetryCount", UNSET)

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

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        merge_entry_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            branch_name=branch_name,
            target_branch=target_branch,
            status=status,
            priority=priority,
            batch_id=batch_id,
            test_command=test_command,
            test_output=test_output,
            test_exit_code=test_exit_code,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            test_started_utc=test_started_utc,
            retry_count=retry_count,
            lease_expires_utc=lease_expires_utc,
            completed_utc=completed_utc,
        )

        merge_entry_input.additional_properties = d
        return merge_entry_input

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
