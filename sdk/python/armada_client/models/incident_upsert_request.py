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

T = TypeVar("T", bound="IncidentUpsertRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "Summary",
    "Status",
    "Severity",
    "EnvironmentId",
    "EnvironmentName",
    "DeploymentId",
    "ReleaseId",
    "VesselId",
    "MissionId",
    "VoyageId",
    "RollbackDeploymentId",
    "ObjectiveIds",
    "Impact",
    "RootCause",
    "RecoveryNotes",
    "Postmortem",
    "DetectedUtc",
    "MitigatedUtc",
    "ClosedUtc",
    "FailureKind",
    "RecoveryAttempts",
    "RescueMissionIds",
)


@_attrs_define
class IncidentUpsertRequest:
    """
    Attributes:
        title (None | str | Unset):
        summary (None | str | Unset):
        status (IncidentStatusEnum | None | Unset):
        severity (IncidentSeverityEnum | None | Unset):
        environment_id (None | str | Unset):
        environment_name (None | str | Unset):
        deployment_id (None | str | Unset):
        release_id (None | str | Unset):
        vessel_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        rollback_deployment_id (None | str | Unset):
        objective_ids (list[str] | None | Unset):
        impact (None | str | Unset):
        root_cause (None | str | Unset):
        recovery_notes (None | str | Unset):
        postmortem (None | str | Unset):
        detected_utc (datetime.datetime | None | Unset):
        mitigated_utc (datetime.datetime | None | Unset):
        closed_utc (datetime.datetime | None | Unset):
        failure_kind (None | str | Unset):
        recovery_attempts (int | None | Unset):
        rescue_mission_ids (list[str] | None | Unset):
    """

    title: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    status: IncidentStatusEnum | None | Unset = UNSET
    severity: IncidentSeverityEnum | None | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    rollback_deployment_id: None | str | Unset = UNSET
    objective_ids: list[str] | None | Unset = UNSET
    impact: None | str | Unset = UNSET
    root_cause: None | str | Unset = UNSET
    recovery_notes: None | str | Unset = UNSET
    postmortem: None | str | Unset = UNSET
    detected_utc: datetime.datetime | None | Unset = UNSET
    mitigated_utc: datetime.datetime | None | Unset = UNSET
    closed_utc: datetime.datetime | None | Unset = UNSET
    failure_kind: None | str | Unset = UNSET
    recovery_attempts: int | None | Unset = UNSET
    rescue_mission_ids: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, IncidentStatusEnum):
            status = self.status.value
        else:
            status = self.status

        severity: None | str | Unset
        if isinstance(self.severity, Unset):
            severity = UNSET
        elif isinstance(self.severity, IncidentSeverityEnum):
            severity = self.severity.value
        else:
            severity = self.severity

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

        objective_ids: list[str] | None | Unset
        if isinstance(self.objective_ids, Unset):
            objective_ids = UNSET
        elif isinstance(self.objective_ids, list):
            objective_ids = self.objective_ids

        else:
            objective_ids = self.objective_ids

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

        detected_utc: None | str | Unset
        if isinstance(self.detected_utc, Unset):
            detected_utc = UNSET
        elif isinstance(self.detected_utc, datetime.datetime):
            detected_utc = utc_text(self.detected_utc)
        else:
            detected_utc = self.detected_utc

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

        recovery_attempts: int | None | Unset
        if isinstance(self.recovery_attempts, Unset):
            recovery_attempts = UNSET
        else:
            recovery_attempts = self.recovery_attempts

        rescue_mission_ids: list[str] | None | Unset
        if isinstance(self.rescue_mission_ids, Unset):
            rescue_mission_ids = UNSET
        elif isinstance(self.rescue_mission_ids, list):
            rescue_mission_ids = self.rescue_mission_ids

        else:
            rescue_mission_ids = self.rescue_mission_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if status is not UNSET:
            field_dict["Status"] = status
        if severity is not UNSET:
            field_dict["Severity"] = severity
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
        if objective_ids is not UNSET:
            field_dict["ObjectiveIds"] = objective_ids
        if impact is not UNSET:
            field_dict["Impact"] = impact
        if root_cause is not UNSET:
            field_dict["RootCause"] = root_cause
        if recovery_notes is not UNSET:
            field_dict["RecoveryNotes"] = recovery_notes
        if postmortem is not UNSET:
            field_dict["Postmortem"] = postmortem
        if detected_utc is not UNSET:
            field_dict["DetectedUtc"] = detected_utc
        if mitigated_utc is not UNSET:
            field_dict["MitigatedUtc"] = mitigated_utc
        if closed_utc is not UNSET:
            field_dict["ClosedUtc"] = closed_utc
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if recovery_attempts is not UNSET:
            field_dict["RecoveryAttempts"] = recovery_attempts
        if rescue_mission_ids is not UNSET:
            field_dict["RescueMissionIds"] = rescue_mission_ids

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_status(data: object) -> IncidentStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = IncidentStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(IncidentStatusEnum | None | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_severity(data: object) -> IncidentSeverityEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                severity_type_0 = IncidentSeverityEnum(data)

                return severity_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(IncidentSeverityEnum | None | Unset, data)

        severity = _parse_severity(d.pop("Severity", UNSET))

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

        def _parse_objective_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                objective_ids_type_0 = cast(list[str], data)

                return objective_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        objective_ids = _parse_objective_ids(d.pop("ObjectiveIds", UNSET))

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

        def _parse_detected_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                detected_utc_type_0 = datetime.datetime.fromisoformat(data)

                return detected_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        detected_utc = _parse_detected_utc(d.pop("DetectedUtc", UNSET))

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

        def _parse_recovery_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        recovery_attempts = _parse_recovery_attempts(d.pop("RecoveryAttempts", UNSET))

        def _parse_rescue_mission_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                rescue_mission_ids_type_0 = cast(list[str], data)

                return rescue_mission_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        rescue_mission_ids = _parse_rescue_mission_ids(d.pop("RescueMissionIds", UNSET))

        incident_upsert_request = cls(
            title=title,
            summary=summary,
            status=status,
            severity=severity,
            environment_id=environment_id,
            environment_name=environment_name,
            deployment_id=deployment_id,
            release_id=release_id,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            rollback_deployment_id=rollback_deployment_id,
            objective_ids=objective_ids,
            impact=impact,
            root_cause=root_cause,
            recovery_notes=recovery_notes,
            postmortem=postmortem,
            detected_utc=detected_utc,
            mitigated_utc=mitigated_utc,
            closed_utc=closed_utc,
            failure_kind=failure_kind,
            recovery_attempts=recovery_attempts,
            rescue_mission_ids=rescue_mission_ids,
        )

        incident_upsert_request.additional_properties = d
        return incident_upsert_request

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
