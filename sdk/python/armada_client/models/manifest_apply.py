from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.manifest_apply_status_enum import ManifestApplyStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.manifest_checklist_item import ManifestChecklistItem
    from ..models.manifest_step import ManifestStep


T = TypeVar("T", bound="ManifestApply")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ApiVersion",
    "ManifestHash",
    "Status",
    "Steps",
    "Checklist",
    "CreatedUtc",
    "UserId",
    "EmployeeId",
    "LineageId",
    "ManifestName",
    "Reason",
    "ProposalId",
    "RevertedUtc",
    "RevertedByUserId",
    "RevertReason",
)


@_attrs_define
class ManifestApply:
    """
    Attributes:
        id (str):
        tenant_id (str):
        api_version (str):
        manifest_hash (str):
        status (ManifestApplyStatusEnum):
        steps (list[ManifestStep]):
        checklist (list[ManifestChecklistItem]):
        created_utc (datetime.datetime):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
        manifest_name (None | str | Unset):
        reason (None | str | Unset):
        proposal_id (None | str | Unset):
        reverted_utc (datetime.datetime | None | Unset):
        reverted_by_user_id (None | str | Unset):
        revert_reason (None | str | Unset):
    """

    id: str
    tenant_id: str
    api_version: str
    manifest_hash: str
    status: ManifestApplyStatusEnum
    steps: list[ManifestStep]
    checklist: list[ManifestChecklistItem]
    created_utc: datetime.datetime
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    manifest_name: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    proposal_id: None | str | Unset = UNSET
    reverted_utc: datetime.datetime | None | Unset = UNSET
    reverted_by_user_id: None | str | Unset = UNSET
    revert_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        api_version = self.api_version

        manifest_hash = self.manifest_hash

        status = self.status.value

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        checklist = []
        for checklist_item_data in self.checklist:
            checklist_item = checklist_item_data.to_dict()
            checklist.append(checklist_item)

        created_utc = utc_text(self.created_utc)

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        manifest_name: None | str | Unset
        if isinstance(self.manifest_name, Unset):
            manifest_name = UNSET
        else:
            manifest_name = self.manifest_name

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        reverted_utc: None | str | Unset
        if isinstance(self.reverted_utc, Unset):
            reverted_utc = UNSET
        elif isinstance(self.reverted_utc, datetime.datetime):
            reverted_utc = utc_text(self.reverted_utc)
        else:
            reverted_utc = self.reverted_utc

        reverted_by_user_id: None | str | Unset
        if isinstance(self.reverted_by_user_id, Unset):
            reverted_by_user_id = UNSET
        else:
            reverted_by_user_id = self.reverted_by_user_id

        revert_reason: None | str | Unset
        if isinstance(self.revert_reason, Unset):
            revert_reason = UNSET
        else:
            revert_reason = self.revert_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "ApiVersion": api_version,
                "ManifestHash": manifest_hash,
                "Status": status,
                "Steps": steps,
                "Checklist": checklist,
                "CreatedUtc": created_utc,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if manifest_name is not UNSET:
            field_dict["ManifestName"] = manifest_name
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id
        if reverted_utc is not UNSET:
            field_dict["RevertedUtc"] = reverted_utc
        if reverted_by_user_id is not UNSET:
            field_dict["RevertedByUserId"] = reverted_by_user_id
        if revert_reason is not UNSET:
            field_dict["RevertReason"] = revert_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.manifest_checklist_item import ManifestChecklistItem  # noqa: PLC0415
        from ..models.manifest_step import ManifestStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        api_version = d.pop("ApiVersion")

        manifest_hash = d.pop("ManifestHash")

        status = ManifestApplyStatusEnum(d.pop("Status"))

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = ManifestStep.from_dict(steps_item_data)

            steps.append(steps_item)

        checklist = []
        _checklist = d.pop("Checklist")
        for checklist_item_data in _checklist:
            checklist_item = ManifestChecklistItem.from_dict(checklist_item_data)

            checklist.append(checklist_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_manifest_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manifest_name = _parse_manifest_name(d.pop("ManifestName", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        def _parse_reverted_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reverted_utc_type_0 = datetime.datetime.fromisoformat(data)

                return reverted_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        reverted_utc = _parse_reverted_utc(d.pop("RevertedUtc", UNSET))

        def _parse_reverted_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reverted_by_user_id = _parse_reverted_by_user_id(d.pop("RevertedByUserId", UNSET))

        def _parse_revert_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revert_reason = _parse_revert_reason(d.pop("RevertReason", UNSET))

        manifest_apply = cls(
            id=id,
            tenant_id=tenant_id,
            api_version=api_version,
            manifest_hash=manifest_hash,
            status=status,
            steps=steps,
            checklist=checklist,
            created_utc=created_utc,
            user_id=user_id,
            employee_id=employee_id,
            lineage_id=lineage_id,
            manifest_name=manifest_name,
            reason=reason,
            proposal_id=proposal_id,
            reverted_utc=reverted_utc,
            reverted_by_user_id=reverted_by_user_id,
            revert_reason=revert_reason,
        )

        manifest_apply.additional_properties = d
        return manifest_apply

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
