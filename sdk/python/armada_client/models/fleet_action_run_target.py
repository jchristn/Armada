from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.fleet_action_target_status_enum import FleetActionTargetStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="FleetActionRunTarget")

_WIRE_NAMES = camel_names(
    "Id",
    "VesselId",
    "VesselName",
    "Status",
    "OutputTruncated",
    "CreatedUtc",
    "LastUpdateUtc",
    "ScanSummary",
    "TenantId",
    "RunId",
    "SkipReason",
    "FailureReason",
    "RenderedText",
    "ExitCode",
    "OutputText",
    "ErrorText",
    "VoyageId",
    "LineageId",
    "StartedUtc",
    "CompletedUtc",
    "DurationMs",
)


@_attrs_define
class FleetActionRunTarget:
    """
    Attributes:
        id (str):
        vessel_id (str):
        vessel_name (str):
        status (FleetActionTargetStatusEnum):
        output_truncated (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        scan_summary (None | str | Unset):
        tenant_id (None | str | Unset):
        run_id (None | str | Unset):
        skip_reason (None | str | Unset):
        failure_reason (None | str | Unset):
        rendered_text (None | str | Unset):
        exit_code (int | None | Unset):
        output_text (None | str | Unset):
        error_text (None | str | Unset):
        voyage_id (None | str | Unset):
        lineage_id (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        duration_ms (int | None | Unset):
    """

    id: str
    vessel_id: str
    vessel_name: str
    status: FleetActionTargetStatusEnum
    output_truncated: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    scan_summary: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    run_id: None | str | Unset = UNSET
    skip_reason: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    rendered_text: None | str | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    output_text: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        vessel_id = self.vessel_id

        vessel_name = self.vessel_name

        status = self.status.value

        output_truncated = self.output_truncated

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        scan_summary: None | str | Unset
        if isinstance(self.scan_summary, Unset):
            scan_summary = UNSET
        else:
            scan_summary = self.scan_summary

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        run_id: None | str | Unset
        if isinstance(self.run_id, Unset):
            run_id = UNSET
        else:
            run_id = self.run_id

        skip_reason: None | str | Unset
        if isinstance(self.skip_reason, Unset):
            skip_reason = UNSET
        else:
            skip_reason = self.skip_reason

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        rendered_text: None | str | Unset
        if isinstance(self.rendered_text, Unset):
            rendered_text = UNSET
        else:
            rendered_text = self.rendered_text

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        output_text: None | str | Unset
        if isinstance(self.output_text, Unset):
            output_text = UNSET
        else:
            output_text = self.output_text

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "VesselId": vessel_id,
                "VesselName": vessel_name,
                "Status": status,
                "OutputTruncated": output_truncated,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if scan_summary is not UNSET:
            field_dict["ScanSummary"] = scan_summary
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if run_id is not UNSET:
            field_dict["RunId"] = run_id
        if skip_reason is not UNSET:
            field_dict["SkipReason"] = skip_reason
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if rendered_text is not UNSET:
            field_dict["RenderedText"] = rendered_text
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if output_text is not UNSET:
            field_dict["OutputText"] = output_text
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        vessel_id = d.pop("VesselId")

        vessel_name = d.pop("VesselName")

        status = FleetActionTargetStatusEnum(d.pop("Status"))

        output_truncated = d.pop("OutputTruncated")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_scan_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scan_summary = _parse_scan_summary(d.pop("ScanSummary", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_id = _parse_run_id(d.pop("RunId", UNSET))

        def _parse_skip_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        skip_reason = _parse_skip_reason(d.pop("SkipReason", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_rendered_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rendered_text = _parse_rendered_text(d.pop("RenderedText", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_output_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output_text = _parse_output_text(d.pop("OutputText", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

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

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        fleet_action_run_target = cls(
            id=id,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            status=status,
            output_truncated=output_truncated,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            scan_summary=scan_summary,
            tenant_id=tenant_id,
            run_id=run_id,
            skip_reason=skip_reason,
            failure_reason=failure_reason,
            rendered_text=rendered_text,
            exit_code=exit_code,
            output_text=output_text,
            error_text=error_text,
            voyage_id=voyage_id,
            lineage_id=lineage_id,
            started_utc=started_utc,
            completed_utc=completed_utc,
            duration_ms=duration_ms,
        )

        fleet_action_run_target.additional_properties = d
        return fleet_action_run_target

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
