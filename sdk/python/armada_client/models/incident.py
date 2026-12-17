from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.incident_severity_enum import IncidentSeverityEnum
from ..models.incident_status_enum import IncidentStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Incident")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "Severity",
    "DetectedUtc",
    "RecoveryAttempts",
    "RescueMissionIds",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Summary",
    "EnvironmentId",
    "EnvironmentName",
    "DeploymentId",
    "ReleaseId",
    "VesselId",
    "MissionId",
    "VoyageId",
    "RollbackDeploymentId",
    "Impact",
    "RootCause",
    "RecoveryNotes",
    "Postmortem",
    "MitigatedUtc",
    "ClosedUtc",
    "FailureKind",
)


@_attrs_define
class Incident:
    """
    Attributes:
        id (str):
        title (str):
        status (IncidentStatusEnum):
        severity (IncidentSeverityEnum):
        detected_utc (datetime.datetime):
        recovery_attempts (int):
        rescue_mission_ids (list[str]):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        summary (None | str | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        deployment_id (None | str | Unset):
        release_id (None | str | Unset):
        vessel_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        rollback_deployment_id (None | str | Unset):
        impact (None | str | Unset):
        root_cause (None | str | Unset):
        recovery_notes (None | str | Unset):
        postmortem (None | str | Unset):
        mitigated_utc (datetime.datetime | None | Unset):
        closed_utc (datetime.datetime | None | Unset):
        failure_kind (None | str | Unset):
    """

    id: str
    title: str
    status: IncidentStatusEnum
    severity: IncidentSeverityEnum
    detected_utc: datetime.datetime
    recovery_attempts: int
    rescue_mission_ids: list[str]
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    rollback_deployment_id: None | str | Unset = UNSET
    impact: None | str | Unset = UNSET
    root_cause: None | str | Unset = UNSET
    recovery_notes: None | str | Unset = UNSET
    postmortem: None | str | Unset = UNSET
    mitigated_utc: datetime.datetime | None | Unset = UNSET
    closed_utc: datetime.datetime | None | Unset = UNSET
    failure_kind: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        severity = self.severity.value

        detected_utc = utc_text(self.detected_utc)

        recovery_attempts = self.recovery_attempts

        rescue_mission_ids = self.rescue_mission_ids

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

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        rollback_deployment_id: None | str | Unset
        if isinstance(self.rollback_deployment_id, Unset):
            rollback_deployment_id = UNSET
        else:
            rollback_deployment_id = self.rollback_deployment_id

        impact: None | str | Unset
        if isinstance(self.impact, Unset):
            impact = UNSET
        else:
            impact = self.impact

        root_cause: None | str | Unset
        if isinstance(self.root_cause, Unset):
            root_cause = UNSET
        else:
            root_cause = self.root_cause

        recovery_notes: None | str | Unset
        if isinstance(self.recovery_notes, Unset):
            recovery_notes = UNSET
        else:
            recovery_notes = self.recovery_notes

        postmortem: None | str | Unset
        if isinstance(self.postmortem, Unset):
            postmortem = UNSET
        else:
            postmortem = self.postmortem

        mitigated_utc: None | str | Unset
        if isinstance(self.mitigated_utc, Unset):
            mitigated_utc = UNSET
        elif isinstance(self.mitigated_utc, datetime.datetime):
            mitigated_utc = utc_text(self.mitigated_utc)
        else:
            mitigated_utc = self.mitigated_utc

        closed_utc: None | str | Unset
        if isinstance(self.closed_utc, Unset):
            closed_utc = UNSET
        elif isinstance(self.closed_utc, datetime.datetime):
            closed_utc = utc_text(self.closed_utc)
        else:
            closed_utc = self.closed_utc

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        else:
            failure_kind = self.failure_kind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "Severity": severity,
                "DetectedUtc": detected_utc,
                "RecoveryAttempts": recovery_attempts,
                "RescueMissionIds": rescue_mission_ids,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if rollback_deployment_id is not UNSET:
            field_dict["RollbackDeploymentId"] = rollback_deployment_id
        if impact is not UNSET:
            field_dict["Impact"] = impact
        if root_cause is not UNSET:
            field_dict["RootCause"] = root_cause
        if recovery_notes is not UNSET:
            field_dict["RecoveryNotes"] = recovery_notes
        if postmortem is not UNSET:
            field_dict["Postmortem"] = postmortem
        if mitigated_utc is not UNSET:
            field_dict["MitigatedUtc"] = mitigated_utc
        if closed_utc is not UNSET:
            field_dict["ClosedUtc"] = closed_utc
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = IncidentStatusEnum(d.pop("Status"))

        severity = IncidentSeverityEnum(d.pop("Severity"))

        detected_utc = datetime.datetime.fromisoformat(d.pop("DetectedUtc"))

        recovery_attempts = d.pop("RecoveryAttempts")

        rescue_mission_ids = cast(list[str], d.pop("RescueMissionIds"))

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

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_rollback_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_deployment_id = _parse_rollback_deployment_id(d.pop("RollbackDeploymentId", UNSET))

        def _parse_impact(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        impact = _parse_impact(d.pop("Impact", UNSET))

        def _parse_root_cause(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_cause = _parse_root_cause(d.pop("RootCause", UNSET))

        def _parse_recovery_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recovery_notes = _parse_recovery_notes(d.pop("RecoveryNotes", UNSET))

        def _parse_postmortem(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        postmortem = _parse_postmortem(d.pop("Postmortem", UNSET))

        def _parse_mitigated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mitigated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return mitigated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        mitigated_utc = _parse_mitigated_utc(d.pop("MitigatedUtc", UNSET))

        def _parse_closed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                closed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return closed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        closed_utc = _parse_closed_utc(d.pop("ClosedUtc", UNSET))

        def _parse_failure_kind(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        incident = cls(
            id=id,
            title=title,
            status=status,
            severity=severity,
            detected_utc=detected_utc,
            recovery_attempts=recovery_attempts,
            rescue_mission_ids=rescue_mission_ids,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            summary=summary,
            environment_id=environment_id,
            environment_name=environment_name,
            deployment_id=deployment_id,
            release_id=release_id,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            rollback_deployment_id=rollback_deployment_id,
            impact=impact,
            root_cause=root_cause,
            recovery_notes=recovery_notes,
            postmortem=postmortem,
            mitigated_utc=mitigated_utc,
            closed_utc=closed_utc,
            failure_kind=failure_kind,
        )

        incident.additional_properties = d
        return incident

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
