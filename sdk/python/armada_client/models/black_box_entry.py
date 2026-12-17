from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..models.black_box_state_enum import BlackBoxStateEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..models.black_box_subject_type_enum import BlackBoxSubjectTypeEnum
from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_record import BlackBoxRecord


T = TypeVar("T", bound="BlackBoxEntry")

_WIRE_NAMES = camel_names(
    "Id",
    "SubjectType",
    "Attempt",
    "IsCurrent",
    "Phase",
    "Step",
    "Triage",
    "CaptureMode",
    "State",
    "Resolution",
    "Pinned",
    "StorageTarget",
    "TotalBytes",
    "ObjectCount",
    "SchemaVersion",
    "RulesVersion",
    "EnrichmentAttempts",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "MissionId",
    "VoyageId",
    "VesselId",
    "FleetId",
    "CaptainId",
    "HarborId",
    "DockId",
    "MergeEntryId",
    "IncidentId",
    "StageOutcomeId",
    "ParentMissionId",
    "MissionTitle",
    "VesselName",
    "SupersedesId",
    "FailureKind",
    "StatusBefore",
    "StatusAfter",
    "Fingerprint",
    "ResolutionNote",
    "ResolutionLink",
    "StoragePrefix",
    "ArmadaVersion",
    "ArmadaCommit",
    "ReasonExcerpt",
    "Summary",
    "LastError",
    "NextAttemptUtc",
    "ExpiresUtc",
    "EnrichedUtc",
    "AnalyzedUtc",
    "ResolvedUtc",
    "Record",
)


@_attrs_define
class BlackBoxEntry:
    """
    Attributes:
        id (str):
        subject_type (BlackBoxSubjectTypeEnum):
        attempt (int):
        is_current (bool):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        triage (BlackBoxTriageEnum):
        capture_mode (BlackBoxCaptureModeEnum):
        state (BlackBoxStateEnum):
        resolution (BlackBoxResolutionEnum):
        pinned (bool):
        storage_target (BlackBoxStorageTargetEnum):
        total_bytes (int):
        object_count (int):
        schema_version (int):
        rules_version (int):
        enrichment_attempts (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        fleet_id (None | str | Unset):
        captain_id (None | str | Unset):
        harbor_id (None | str | Unset):
        dock_id (None | str | Unset):
        merge_entry_id (None | str | Unset):
        incident_id (None | str | Unset):
        stage_outcome_id (None | str | Unset):
        parent_mission_id (None | str | Unset):
        mission_title (None | str | Unset):
        vessel_name (None | str | Unset):
        supersedes_id (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        status_before (None | str | Unset):
        status_after (None | str | Unset):
        fingerprint (None | str | Unset):
        resolution_note (None | str | Unset):
        resolution_link (None | str | Unset):
        storage_prefix (None | str | Unset):
        armada_version (None | str | Unset):
        armada_commit (None | str | Unset):
        reason_excerpt (None | str | Unset):
        summary (None | str | Unset):
        last_error (None | str | Unset):
        next_attempt_utc (datetime.datetime | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        enriched_utc (datetime.datetime | None | Unset):
        analyzed_utc (datetime.datetime | None | Unset):
        resolved_utc (datetime.datetime | None | Unset):
        record (BlackBoxRecord | None | Unset):
    """

    id: str
    subject_type: BlackBoxSubjectTypeEnum
    attempt: int
    is_current: bool
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    triage: BlackBoxTriageEnum
    capture_mode: BlackBoxCaptureModeEnum
    state: BlackBoxStateEnum
    resolution: BlackBoxResolutionEnum
    pinned: bool
    storage_target: BlackBoxStorageTargetEnum
    total_bytes: int
    object_count: int
    schema_version: int
    rules_version: int
    enrichment_attempts: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    merge_entry_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    stage_outcome_id: None | str | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    mission_title: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    supersedes_id: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    status_before: None | str | Unset = UNSET
    status_after: None | str | Unset = UNSET
    fingerprint: None | str | Unset = UNSET
    resolution_note: None | str | Unset = UNSET
    resolution_link: None | str | Unset = UNSET
    storage_prefix: None | str | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    armada_commit: None | str | Unset = UNSET
    reason_excerpt: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    last_error: None | str | Unset = UNSET
    next_attempt_utc: datetime.datetime | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    enriched_utc: datetime.datetime | None | Unset = UNSET
    analyzed_utc: datetime.datetime | None | Unset = UNSET
    resolved_utc: datetime.datetime | None | Unset = UNSET
    record: BlackBoxRecord | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_record import BlackBoxRecord  # noqa: PLC0415

        id = self.id

        subject_type = self.subject_type.value

        attempt = self.attempt

        is_current = self.is_current

        phase = self.phase.value

        step = self.step.value

        triage = self.triage.value

        capture_mode = self.capture_mode.value

        state = self.state.value

        resolution = self.resolution.value

        pinned = self.pinned

        storage_target = self.storage_target.value

        total_bytes = self.total_bytes

        object_count = self.object_count

        schema_version = self.schema_version

        rules_version = self.rules_version

        enrichment_attempts = self.enrichment_attempts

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

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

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

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        merge_entry_id: None | str | Unset
        if isinstance(self.merge_entry_id, Unset):
            merge_entry_id = UNSET
        else:
            merge_entry_id = self.merge_entry_id

        incident_id: None | str | Unset
        if isinstance(self.incident_id, Unset):
            incident_id = UNSET
        else:
            incident_id = self.incident_id

        stage_outcome_id: None | str | Unset
        if isinstance(self.stage_outcome_id, Unset):
            stage_outcome_id = UNSET
        else:
            stage_outcome_id = self.stage_outcome_id

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        supersedes_id: None | str | Unset
        if isinstance(self.supersedes_id, Unset):
            supersedes_id = UNSET
        else:
            supersedes_id = self.supersedes_id

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        status_before: None | str | Unset
        if isinstance(self.status_before, Unset):
            status_before = UNSET
        else:
            status_before = self.status_before

        status_after: None | str | Unset
        if isinstance(self.status_after, Unset):
            status_after = UNSET
        else:
            status_after = self.status_after

        fingerprint: None | str | Unset
        if isinstance(self.fingerprint, Unset):
            fingerprint = UNSET
        else:
            fingerprint = self.fingerprint

        resolution_note: None | str | Unset
        if isinstance(self.resolution_note, Unset):
            resolution_note = UNSET
        else:
            resolution_note = self.resolution_note

        resolution_link: None | str | Unset
        if isinstance(self.resolution_link, Unset):
            resolution_link = UNSET
        else:
            resolution_link = self.resolution_link

        storage_prefix: None | str | Unset
        if isinstance(self.storage_prefix, Unset):
            storage_prefix = UNSET
        else:
            storage_prefix = self.storage_prefix

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        armada_commit: None | str | Unset
        if isinstance(self.armada_commit, Unset):
            armada_commit = UNSET
        else:
            armada_commit = self.armada_commit

        reason_excerpt: None | str | Unset
        if isinstance(self.reason_excerpt, Unset):
            reason_excerpt = UNSET
        else:
            reason_excerpt = self.reason_excerpt

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        next_attempt_utc: None | str | Unset
        if isinstance(self.next_attempt_utc, Unset):
            next_attempt_utc = UNSET
        elif isinstance(self.next_attempt_utc, datetime.datetime):
            next_attempt_utc = utc_text(self.next_attempt_utc)
        else:
            next_attempt_utc = self.next_attempt_utc

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        enriched_utc: None | str | Unset
        if isinstance(self.enriched_utc, Unset):
            enriched_utc = UNSET
        elif isinstance(self.enriched_utc, datetime.datetime):
            enriched_utc = utc_text(self.enriched_utc)
        else:
            enriched_utc = self.enriched_utc

        analyzed_utc: None | str | Unset
        if isinstance(self.analyzed_utc, Unset):
            analyzed_utc = UNSET
        elif isinstance(self.analyzed_utc, datetime.datetime):
            analyzed_utc = utc_text(self.analyzed_utc)
        else:
            analyzed_utc = self.analyzed_utc

        resolved_utc: None | str | Unset
        if isinstance(self.resolved_utc, Unset):
            resolved_utc = UNSET
        elif isinstance(self.resolved_utc, datetime.datetime):
            resolved_utc = utc_text(self.resolved_utc)
        else:
            resolved_utc = self.resolved_utc

        record: dict[str, Any] | None | Unset
        if isinstance(self.record, Unset):
            record = UNSET
        elif isinstance(self.record, BlackBoxRecord):
            record = self.record.to_dict()
        else:
            record = self.record

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "SubjectType": subject_type,
                "Attempt": attempt,
                "IsCurrent": is_current,
                "Phase": phase,
                "Step": step,
                "Triage": triage,
                "CaptureMode": capture_mode,
                "State": state,
                "Resolution": resolution,
                "Pinned": pinned,
                "StorageTarget": storage_target,
                "TotalBytes": total_bytes,
                "ObjectCount": object_count,
                "SchemaVersion": schema_version,
                "RulesVersion": rules_version,
                "EnrichmentAttempts": enrichment_attempts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if merge_entry_id is not UNSET:
            field_dict["MergeEntryId"] = merge_entry_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if stage_outcome_id is not UNSET:
            field_dict["StageOutcomeId"] = stage_outcome_id
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if supersedes_id is not UNSET:
            field_dict["SupersedesId"] = supersedes_id
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if status_before is not UNSET:
            field_dict["StatusBefore"] = status_before
        if status_after is not UNSET:
            field_dict["StatusAfter"] = status_after
        if fingerprint is not UNSET:
            field_dict["Fingerprint"] = fingerprint
        if resolution_note is not UNSET:
            field_dict["ResolutionNote"] = resolution_note
        if resolution_link is not UNSET:
            field_dict["ResolutionLink"] = resolution_link
        if storage_prefix is not UNSET:
            field_dict["StoragePrefix"] = storage_prefix
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version
        if armada_commit is not UNSET:
            field_dict["ArmadaCommit"] = armada_commit
        if reason_excerpt is not UNSET:
            field_dict["ReasonExcerpt"] = reason_excerpt
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if last_error is not UNSET:
            field_dict["LastError"] = last_error
        if next_attempt_utc is not UNSET:
            field_dict["NextAttemptUtc"] = next_attempt_utc
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if enriched_utc is not UNSET:
            field_dict["EnrichedUtc"] = enriched_utc
        if analyzed_utc is not UNSET:
            field_dict["AnalyzedUtc"] = analyzed_utc
        if resolved_utc is not UNSET:
            field_dict["ResolvedUtc"] = resolved_utc
        if record is not UNSET:
            field_dict["Record"] = record

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_record import BlackBoxRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        subject_type = BlackBoxSubjectTypeEnum(d.pop("SubjectType"))

        attempt = d.pop("Attempt")

        is_current = d.pop("IsCurrent")

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        triage = BlackBoxTriageEnum(d.pop("Triage"))

        capture_mode = BlackBoxCaptureModeEnum(d.pop("CaptureMode"))

        state = BlackBoxStateEnum(d.pop("State"))

        resolution = BlackBoxResolutionEnum(d.pop("Resolution"))

        pinned = d.pop("Pinned")

        storage_target = BlackBoxStorageTargetEnum(d.pop("StorageTarget"))

        total_bytes = d.pop("TotalBytes")

        object_count = d.pop("ObjectCount")

        schema_version = d.pop("SchemaVersion")

        rules_version = d.pop("RulesVersion")

        enrichment_attempts = d.pop("EnrichmentAttempts")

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

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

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

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_merge_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merge_entry_id = _parse_merge_entry_id(d.pop("MergeEntryId", UNSET))

        def _parse_incident_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incident_id = _parse_incident_id(d.pop("IncidentId", UNSET))

        def _parse_stage_outcome_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stage_outcome_id = _parse_stage_outcome_id(d.pop("StageOutcomeId", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_supersedes_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        supersedes_id = _parse_supersedes_id(d.pop("SupersedesId", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_status_before(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status_before = _parse_status_before(d.pop("StatusBefore", UNSET))

        def _parse_status_after(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status_after = _parse_status_after(d.pop("StatusAfter", UNSET))

        def _parse_fingerprint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fingerprint = _parse_fingerprint(d.pop("Fingerprint", UNSET))

        def _parse_resolution_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        resolution_note = _parse_resolution_note(d.pop("ResolutionNote", UNSET))

        def _parse_resolution_link(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        resolution_link = _parse_resolution_link(d.pop("ResolutionLink", UNSET))

        def _parse_storage_prefix(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        storage_prefix = _parse_storage_prefix(d.pop("StoragePrefix", UNSET))

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        def _parse_armada_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_commit = _parse_armada_commit(d.pop("ArmadaCommit", UNSET))

        def _parse_reason_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_excerpt = _parse_reason_excerpt(d.pop("ReasonExcerpt", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        def _parse_next_attempt_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_attempt_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_attempt_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_attempt_utc = _parse_next_attempt_utc(d.pop("NextAttemptUtc", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        def _parse_enriched_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                enriched_utc_type_0 = datetime.datetime.fromisoformat(data)

                return enriched_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        enriched_utc = _parse_enriched_utc(d.pop("EnrichedUtc", UNSET))

        def _parse_analyzed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                analyzed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return analyzed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        analyzed_utc = _parse_analyzed_utc(d.pop("AnalyzedUtc", UNSET))

        def _parse_resolved_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resolved_utc_type_0 = datetime.datetime.fromisoformat(data)

                return resolved_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        resolved_utc = _parse_resolved_utc(d.pop("ResolvedUtc", UNSET))

        def _parse_record(data: object) -> BlackBoxRecord | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                record_type_0 = BlackBoxRecord.from_dict(data)

                return record_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxRecord | None | Unset, data)

        record = _parse_record(d.pop("Record", UNSET))

        black_box_entry = cls(
            id=id,
            subject_type=subject_type,
            attempt=attempt,
            is_current=is_current,
            phase=phase,
            step=step,
            triage=triage,
            capture_mode=capture_mode,
            state=state,
            resolution=resolution,
            pinned=pinned,
            storage_target=storage_target,
            total_bytes=total_bytes,
            object_count=object_count,
            schema_version=schema_version,
            rules_version=rules_version,
            enrichment_attempts=enrichment_attempts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            dock_id=dock_id,
            merge_entry_id=merge_entry_id,
            incident_id=incident_id,
            stage_outcome_id=stage_outcome_id,
            parent_mission_id=parent_mission_id,
            mission_title=mission_title,
            vessel_name=vessel_name,
            supersedes_id=supersedes_id,
            failure_kind=failure_kind,
            status_before=status_before,
            status_after=status_after,
            fingerprint=fingerprint,
            resolution_note=resolution_note,
            resolution_link=resolution_link,
            storage_prefix=storage_prefix,
            armada_version=armada_version,
            armada_commit=armada_commit,
            reason_excerpt=reason_excerpt,
            summary=summary,
            last_error=last_error,
            next_attempt_utc=next_attempt_utc,
            expires_utc=expires_utc,
            enriched_utc=enriched_utc,
            analyzed_utc=analyzed_utc,
            resolved_utc=resolved_utc,
            record=record,
        )

        black_box_entry.additional_properties = d
        return black_box_entry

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
