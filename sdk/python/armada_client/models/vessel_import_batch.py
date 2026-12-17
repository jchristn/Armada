from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_import_batch_status_enum import VesselImportBatchStatusEnum
from ..models.vessel_import_categorization_status_enum import VesselImportCategorizationStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselImportBatch")

_WIRE_NAMES = camel_names(
    "Id",
    "Status",
    "RequestedPathCount",
    "CandidateCount",
    "CreatedCount",
    "SkippedCount",
    "FailedCount",
    "Truncated",
    "CategorizationStatus",
    "CategorizationApplyAutomatically",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "HarborId",
    "FleetId",
    "JobId",
    "DiscoveryJobId",
    "ErrorMessage",
    "CategorizationCaptainId",
    "CategorizationJobId",
    "CategorizationPrompt",
    "CategorizationError",
    "CategorizationStartedUtc",
    "CategorizationCompletedUtc",
    "CompletedUtc",
)


@_attrs_define
class VesselImportBatch:
    """
    Attributes:
        id (str):
        status (VesselImportBatchStatusEnum):
        requested_path_count (int):
        candidate_count (int):
        created_count (int):
        skipped_count (int):
        failed_count (int):
        truncated (bool):
        categorization_status (VesselImportCategorizationStatusEnum):
        categorization_apply_automatically (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        harbor_id (None | str | Unset):
        fleet_id (None | str | Unset):
        job_id (None | str | Unset):
        discovery_job_id (None | str | Unset):
        error_message (None | str | Unset):
        categorization_captain_id (None | str | Unset):
        categorization_job_id (None | str | Unset):
        categorization_prompt (None | str | Unset):
        categorization_error (None | str | Unset):
        categorization_started_utc (datetime.datetime | None | Unset):
        categorization_completed_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    status: VesselImportBatchStatusEnum
    requested_path_count: int
    candidate_count: int
    created_count: int
    skipped_count: int
    failed_count: int
    truncated: bool
    categorization_status: VesselImportCategorizationStatusEnum
    categorization_apply_automatically: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    job_id: None | str | Unset = UNSET
    discovery_job_id: None | str | Unset = UNSET
    error_message: None | str | Unset = UNSET
    categorization_captain_id: None | str | Unset = UNSET
    categorization_job_id: None | str | Unset = UNSET
    categorization_prompt: None | str | Unset = UNSET
    categorization_error: None | str | Unset = UNSET
    categorization_started_utc: datetime.datetime | None | Unset = UNSET
    categorization_completed_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        status = self.status.value

        requested_path_count = self.requested_path_count

        candidate_count = self.candidate_count

        created_count = self.created_count

        skipped_count = self.skipped_count

        failed_count = self.failed_count

        truncated = self.truncated

        categorization_status = self.categorization_status.value

        categorization_apply_automatically = self.categorization_apply_automatically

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

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        job_id: None | str | Unset
        if isinstance(self.job_id, Unset):
            job_id = UNSET
        else:
            job_id = self.job_id

        discovery_job_id: None | str | Unset
        if isinstance(self.discovery_job_id, Unset):
            discovery_job_id = UNSET
        else:
            discovery_job_id = self.discovery_job_id

        error_message: None | str | Unset
        if isinstance(self.error_message, Unset):
            error_message = UNSET
        else:
            error_message = self.error_message

        categorization_captain_id: None | str | Unset
        if isinstance(self.categorization_captain_id, Unset):
            categorization_captain_id = UNSET
        else:
            categorization_captain_id = self.categorization_captain_id

        categorization_job_id: None | str | Unset
        if isinstance(self.categorization_job_id, Unset):
            categorization_job_id = UNSET
        else:
            categorization_job_id = self.categorization_job_id

        categorization_prompt: None | str | Unset
        if isinstance(self.categorization_prompt, Unset):
            categorization_prompt = UNSET
        else:
            categorization_prompt = self.categorization_prompt

        categorization_error: None | str | Unset
        if isinstance(self.categorization_error, Unset):
            categorization_error = UNSET
        else:
            categorization_error = self.categorization_error

        categorization_started_utc: None | str | Unset
        if isinstance(self.categorization_started_utc, Unset):
            categorization_started_utc = UNSET
        elif isinstance(self.categorization_started_utc, datetime.datetime):
            categorization_started_utc = utc_text(self.categorization_started_utc)
        else:
            categorization_started_utc = self.categorization_started_utc

        categorization_completed_utc: None | str | Unset
        if isinstance(self.categorization_completed_utc, Unset):
            categorization_completed_utc = UNSET
        elif isinstance(self.categorization_completed_utc, datetime.datetime):
            categorization_completed_utc = utc_text(self.categorization_completed_utc)
        else:
            categorization_completed_utc = self.categorization_completed_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Status": status,
                "RequestedPathCount": requested_path_count,
                "CandidateCount": candidate_count,
                "CreatedCount": created_count,
                "SkippedCount": skipped_count,
                "FailedCount": failed_count,
                "Truncated": truncated,
                "CategorizationStatus": categorization_status,
                "CategorizationApplyAutomatically": categorization_apply_automatically,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if job_id is not UNSET:
            field_dict["JobId"] = job_id
        if discovery_job_id is not UNSET:
            field_dict["DiscoveryJobId"] = discovery_job_id
        if error_message is not UNSET:
            field_dict["ErrorMessage"] = error_message
        if categorization_captain_id is not UNSET:
            field_dict["CategorizationCaptainId"] = categorization_captain_id
        if categorization_job_id is not UNSET:
            field_dict["CategorizationJobId"] = categorization_job_id
        if categorization_prompt is not UNSET:
            field_dict["CategorizationPrompt"] = categorization_prompt
        if categorization_error is not UNSET:
            field_dict["CategorizationError"] = categorization_error
        if categorization_started_utc is not UNSET:
            field_dict["CategorizationStartedUtc"] = categorization_started_utc
        if categorization_completed_utc is not UNSET:
            field_dict["CategorizationCompletedUtc"] = categorization_completed_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        status = VesselImportBatchStatusEnum(d.pop("Status"))

        requested_path_count = d.pop("RequestedPathCount")

        candidate_count = d.pop("CandidateCount")

        created_count = d.pop("CreatedCount")

        skipped_count = d.pop("SkippedCount")

        failed_count = d.pop("FailedCount")

        truncated = d.pop("Truncated")

        categorization_status = VesselImportCategorizationStatusEnum(d.pop("CategorizationStatus"))

        categorization_apply_automatically = d.pop("CategorizationApplyAutomatically")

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

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        job_id = _parse_job_id(d.pop("JobId", UNSET))

        def _parse_discovery_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        discovery_job_id = _parse_discovery_job_id(d.pop("DiscoveryJobId", UNSET))

        def _parse_error_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_message = _parse_error_message(d.pop("ErrorMessage", UNSET))

        def _parse_categorization_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        categorization_captain_id = _parse_categorization_captain_id(d.pop("CategorizationCaptainId", UNSET))

        def _parse_categorization_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        categorization_job_id = _parse_categorization_job_id(d.pop("CategorizationJobId", UNSET))

        def _parse_categorization_prompt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        categorization_prompt = _parse_categorization_prompt(d.pop("CategorizationPrompt", UNSET))

        def _parse_categorization_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        categorization_error = _parse_categorization_error(d.pop("CategorizationError", UNSET))

        def _parse_categorization_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                categorization_started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return categorization_started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        categorization_started_utc = _parse_categorization_started_utc(d.pop("CategorizationStartedUtc", UNSET))

        def _parse_categorization_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                categorization_completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return categorization_completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        categorization_completed_utc = _parse_categorization_completed_utc(d.pop("CategorizationCompletedUtc", UNSET))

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

        vessel_import_batch = cls(
            id=id,
            status=status,
            requested_path_count=requested_path_count,
            candidate_count=candidate_count,
            created_count=created_count,
            skipped_count=skipped_count,
            failed_count=failed_count,
            truncated=truncated,
            categorization_status=categorization_status,
            categorization_apply_automatically=categorization_apply_automatically,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            harbor_id=harbor_id,
            fleet_id=fleet_id,
            job_id=job_id,
            discovery_job_id=discovery_job_id,
            error_message=error_message,
            categorization_captain_id=categorization_captain_id,
            categorization_job_id=categorization_job_id,
            categorization_prompt=categorization_prompt,
            categorization_error=categorization_error,
            categorization_started_utc=categorization_started_utc,
            categorization_completed_utc=categorization_completed_utc,
            completed_utc=completed_utc,
        )

        vessel_import_batch.additional_properties = d
        return vessel_import_batch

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
