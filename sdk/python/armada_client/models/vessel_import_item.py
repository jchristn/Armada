from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_import_candidate_status_enum import VesselImportCandidateStatusEnum
from ..models.vessel_import_outcome_enum import VesselImportOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselImportItem")

_WIRE_NAMES = camel_names(
    "Id",
    "Path",
    "ProposedName",
    "CandidateStatus",
    "Outcome",
    "Selected",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "BatchId",
    "RemoteUrl",
    "DefaultBranch",
    "ExistingVesselId",
    "OutcomeReason",
    "OutcomeMessage",
    "VesselId",
)


@_attrs_define
class VesselImportItem:
    """
    Attributes:
        id (str):
        path (str):
        proposed_name (str):
        candidate_status (VesselImportCandidateStatusEnum):
        outcome (VesselImportOutcomeEnum):
        selected (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        batch_id (None | str | Unset):
        remote_url (None | str | Unset):
        default_branch (None | str | Unset):
        existing_vessel_id (None | str | Unset):
        outcome_reason (None | str | Unset):
        outcome_message (None | str | Unset):
        vessel_id (None | str | Unset):
    """

    id: str
    path: str
    proposed_name: str
    candidate_status: VesselImportCandidateStatusEnum
    outcome: VesselImportOutcomeEnum
    selected: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    batch_id: None | str | Unset = UNSET
    remote_url: None | str | Unset = UNSET
    default_branch: None | str | Unset = UNSET
    existing_vessel_id: None | str | Unset = UNSET
    outcome_reason: None | str | Unset = UNSET
    outcome_message: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        path = self.path

        proposed_name = self.proposed_name

        candidate_status = self.candidate_status.value

        outcome = self.outcome.value

        selected = self.selected

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        batch_id: None | str | Unset
        if isinstance(self.batch_id, Unset):
            batch_id = UNSET
        else:
            batch_id = self.batch_id

        remote_url: None | str | Unset
        if isinstance(self.remote_url, Unset):
            remote_url = UNSET
        else:
            remote_url = self.remote_url

        default_branch: None | str | Unset
        if isinstance(self.default_branch, Unset):
            default_branch = UNSET
        else:
            default_branch = self.default_branch

        existing_vessel_id: None | str | Unset
        if isinstance(self.existing_vessel_id, Unset):
            existing_vessel_id = UNSET
        else:
            existing_vessel_id = self.existing_vessel_id

        outcome_reason: None | str | Unset
        if isinstance(self.outcome_reason, Unset):
            outcome_reason = UNSET
        else:
            outcome_reason = self.outcome_reason

        outcome_message: None | str | Unset
        if isinstance(self.outcome_message, Unset):
            outcome_message = UNSET
        else:
            outcome_message = self.outcome_message

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Path": path,
                "ProposedName": proposed_name,
                "CandidateStatus": candidate_status,
                "Outcome": outcome,
                "Selected": selected,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if batch_id is not UNSET:
            field_dict["BatchId"] = batch_id
        if remote_url is not UNSET:
            field_dict["RemoteUrl"] = remote_url
        if default_branch is not UNSET:
            field_dict["DefaultBranch"] = default_branch
        if existing_vessel_id is not UNSET:
            field_dict["ExistingVesselId"] = existing_vessel_id
        if outcome_reason is not UNSET:
            field_dict["OutcomeReason"] = outcome_reason
        if outcome_message is not UNSET:
            field_dict["OutcomeMessage"] = outcome_message
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        path = d.pop("Path")

        proposed_name = d.pop("ProposedName")

        candidate_status = VesselImportCandidateStatusEnum(d.pop("CandidateStatus"))

        outcome = VesselImportOutcomeEnum(d.pop("Outcome"))

        selected = d.pop("Selected")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_batch_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        batch_id = _parse_batch_id(d.pop("BatchId", UNSET))

        def _parse_remote_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        remote_url = _parse_remote_url(d.pop("RemoteUrl", UNSET))

        def _parse_default_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_branch = _parse_default_branch(d.pop("DefaultBranch", UNSET))

        def _parse_existing_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        existing_vessel_id = _parse_existing_vessel_id(d.pop("ExistingVesselId", UNSET))

        def _parse_outcome_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        outcome_reason = _parse_outcome_reason(d.pop("OutcomeReason", UNSET))

        def _parse_outcome_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        outcome_message = _parse_outcome_message(d.pop("OutcomeMessage", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        vessel_import_item = cls(
            id=id,
            path=path,
            proposed_name=proposed_name,
            candidate_status=candidate_status,
            outcome=outcome,
            selected=selected,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            batch_id=batch_id,
            remote_url=remote_url,
            default_branch=default_branch,
            existing_vessel_id=existing_vessel_id,
            outcome_reason=outcome_reason,
            outcome_message=outcome_message,
            vessel_id=vessel_id,
        )

        vessel_import_item.additional_properties = d
        return vessel_import_item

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
