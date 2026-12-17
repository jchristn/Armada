from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..models.black_box_confidence_enum import BlackBoxConfidenceEnum
from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_resolution_enum import BlackBoxResolutionEnum
from ..models.black_box_self_healable_enum import BlackBoxSelfHealableEnum
from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..models.black_box_state_enum import BlackBoxStateEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.black_box_subject_type_enum import BlackBoxSubjectTypeEnum
from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_finding import BlackBoxFinding
    from ..models.black_box_proposed_change import BlackBoxProposedChange
    from ..models.black_box_recovery_path import BlackBoxRecoveryPath


T = TypeVar("T", bound="BlackBoxDigest")

_WIRE_NAMES = camel_names(
    "EntryId",
    "SubjectType",
    "Attempt",
    "CaptureMode",
    "State",
    "Phase",
    "Step",
    "Triage",
    "TriageSuspected",
    "ResilienceInScope",
    "SelfHealable",
    "ResilienceSeverity",
    "Why",
    "RecoveryPaths",
    "ConflictedFileTotal",
    "ObjectCount",
    "Resolution",
    "CreatedUtc",
    "MissionId",
    "VoyageId",
    "Title",
    "VesselName",
    "Host",
    "SourceFile",
    "SourceLine",
    "Method",
    "Kind",
    "Reason",
    "Mechanism",
    "StatusBefore",
    "StatusAfter",
    "TriageConfidence",
    "SelfHealingProposal",
    "DetectionGap",
    "TopProposedChange",
    "Summary",
)


@_attrs_define
class BlackBoxDigest:
    """
    Attributes:
        entry_id (str):
        subject_type (BlackBoxSubjectTypeEnum):
        attempt (int):
        capture_mode (BlackBoxCaptureModeEnum):
        state (BlackBoxStateEnum):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        triage (BlackBoxTriageEnum):
        triage_suspected (bool):
        resilience_in_scope (bool):
        self_healable (BlackBoxSelfHealableEnum):
        resilience_severity (BlackBoxSeverityEnum):
        why (list[BlackBoxFinding]):
        recovery_paths (list[BlackBoxRecoveryPath]):
        conflicted_file_total (int):
        object_count (int):
        resolution (BlackBoxResolutionEnum):
        created_utc (datetime.datetime):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        title (None | str | Unset):
        vessel_name (None | str | Unset):
        host (None | str | Unset):
        source_file (None | str | Unset):
        source_line (int | None | Unset):
        method (None | str | Unset):
        kind (MissionFailureKindEnum | None | Unset):
        reason (None | str | Unset):
        mechanism (None | str | Unset):
        status_before (None | str | Unset):
        status_after (None | str | Unset):
        triage_confidence (BlackBoxConfidenceEnum | None | Unset):
        self_healing_proposal (None | str | Unset):
        detection_gap (None | str | Unset):
        top_proposed_change (BlackBoxProposedChange | None | Unset):
        summary (None | str | Unset):
    """

    entry_id: str
    subject_type: BlackBoxSubjectTypeEnum
    attempt: int
    capture_mode: BlackBoxCaptureModeEnum
    state: BlackBoxStateEnum
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    triage: BlackBoxTriageEnum
    triage_suspected: bool
    resilience_in_scope: bool
    self_healable: BlackBoxSelfHealableEnum
    resilience_severity: BlackBoxSeverityEnum
    why: list[BlackBoxFinding]
    recovery_paths: list[BlackBoxRecoveryPath]
    conflicted_file_total: int
    object_count: int
    resolution: BlackBoxResolutionEnum
    created_utc: datetime.datetime
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    host: None | str | Unset = UNSET
    source_file: None | str | Unset = UNSET
    source_line: int | None | Unset = UNSET
    method: None | str | Unset = UNSET
    kind: MissionFailureKindEnum | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    mechanism: None | str | Unset = UNSET
    status_before: None | str | Unset = UNSET
    status_after: None | str | Unset = UNSET
    triage_confidence: BlackBoxConfidenceEnum | None | Unset = UNSET
    self_healing_proposal: None | str | Unset = UNSET
    detection_gap: None | str | Unset = UNSET
    top_proposed_change: BlackBoxProposedChange | None | Unset = UNSET
    summary: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_proposed_change import BlackBoxProposedChange  # noqa: PLC0415

        entry_id = self.entry_id

        subject_type = self.subject_type.value

        attempt = self.attempt

        capture_mode = self.capture_mode.value

        state = self.state.value

        phase = self.phase.value

        step = self.step.value

        triage = self.triage.value

        triage_suspected = self.triage_suspected

        resilience_in_scope = self.resilience_in_scope

        self_healable = self.self_healable.value

        resilience_severity = self.resilience_severity.value

        why = []
        for why_item_data in self.why:
            why_item = why_item_data.to_dict()
            why.append(why_item)

        recovery_paths = []
        for recovery_paths_item_data in self.recovery_paths:
            recovery_paths_item = recovery_paths_item_data.to_dict()
            recovery_paths.append(recovery_paths_item)

        conflicted_file_total = self.conflicted_file_total

        object_count = self.object_count

        resolution = self.resolution.value

        created_utc = utc_text(self.created_utc)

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

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        host: None | str | Unset
        if isinstance(self.host, Unset):
            host = UNSET
        else:
            host = self.host

        source_file: None | str | Unset
        if isinstance(self.source_file, Unset):
            source_file = UNSET
        else:
            source_file = self.source_file

        source_line: int | None | Unset
        if isinstance(self.source_line, Unset):
            source_line = UNSET
        else:
            source_line = self.source_line

        method: None | str | Unset
        if isinstance(self.method, Unset):
            method = UNSET
        else:
            method = self.method

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, MissionFailureKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        mechanism: None | str | Unset
        if isinstance(self.mechanism, Unset):
            mechanism = UNSET
        else:
            mechanism = self.mechanism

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

        triage_confidence: None | str | Unset
        if isinstance(self.triage_confidence, Unset):
            triage_confidence = UNSET
        elif isinstance(self.triage_confidence, BlackBoxConfidenceEnum):
            triage_confidence = self.triage_confidence.value
        else:
            triage_confidence = self.triage_confidence

        self_healing_proposal: None | str | Unset
        if isinstance(self.self_healing_proposal, Unset):
            self_healing_proposal = UNSET
        else:
            self_healing_proposal = self.self_healing_proposal

        detection_gap: None | str | Unset
        if isinstance(self.detection_gap, Unset):
            detection_gap = UNSET
        else:
            detection_gap = self.detection_gap

        top_proposed_change: dict[str, Any] | None | Unset
        if isinstance(self.top_proposed_change, Unset):
            top_proposed_change = UNSET
        elif isinstance(self.top_proposed_change, BlackBoxProposedChange):
            top_proposed_change = self.top_proposed_change.to_dict()
        else:
            top_proposed_change = self.top_proposed_change

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "SubjectType": subject_type,
                "Attempt": attempt,
                "CaptureMode": capture_mode,
                "State": state,
                "Phase": phase,
                "Step": step,
                "Triage": triage,
                "TriageSuspected": triage_suspected,
                "ResilienceInScope": resilience_in_scope,
                "SelfHealable": self_healable,
                "ResilienceSeverity": resilience_severity,
                "Why": why,
                "RecoveryPaths": recovery_paths,
                "ConflictedFileTotal": conflicted_file_total,
                "ObjectCount": object_count,
                "Resolution": resolution,
                "CreatedUtc": created_utc,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if title is not UNSET:
            field_dict["Title"] = title
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if host is not UNSET:
            field_dict["Host"] = host
        if source_file is not UNSET:
            field_dict["SourceFile"] = source_file
        if source_line is not UNSET:
            field_dict["SourceLine"] = source_line
        if method is not UNSET:
            field_dict["Method"] = method
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if mechanism is not UNSET:
            field_dict["Mechanism"] = mechanism
        if status_before is not UNSET:
            field_dict["StatusBefore"] = status_before
        if status_after is not UNSET:
            field_dict["StatusAfter"] = status_after
        if triage_confidence is not UNSET:
            field_dict["TriageConfidence"] = triage_confidence
        if self_healing_proposal is not UNSET:
            field_dict["SelfHealingProposal"] = self_healing_proposal
        if detection_gap is not UNSET:
            field_dict["DetectionGap"] = detection_gap
        if top_proposed_change is not UNSET:
            field_dict["TopProposedChange"] = top_proposed_change
        if summary is not UNSET:
            field_dict["Summary"] = summary

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_finding import BlackBoxFinding  # noqa: PLC0415
        from ..models.black_box_proposed_change import BlackBoxProposedChange  # noqa: PLC0415
        from ..models.black_box_recovery_path import BlackBoxRecoveryPath  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        subject_type = BlackBoxSubjectTypeEnum(d.pop("SubjectType"))

        attempt = d.pop("Attempt")

        capture_mode = BlackBoxCaptureModeEnum(d.pop("CaptureMode"))

        state = BlackBoxStateEnum(d.pop("State"))

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        triage = BlackBoxTriageEnum(d.pop("Triage"))

        triage_suspected = d.pop("TriageSuspected")

        resilience_in_scope = d.pop("ResilienceInScope")

        self_healable = BlackBoxSelfHealableEnum(d.pop("SelfHealable"))

        resilience_severity = BlackBoxSeverityEnum(d.pop("ResilienceSeverity"))

        why = []
        _why = d.pop("Why")
        for why_item_data in _why:
            why_item = BlackBoxFinding.from_dict(why_item_data)

            why.append(why_item)

        recovery_paths = []
        _recovery_paths = d.pop("RecoveryPaths")
        for recovery_paths_item_data in _recovery_paths:
            recovery_paths_item = BlackBoxRecoveryPath.from_dict(recovery_paths_item_data)

            recovery_paths.append(recovery_paths_item)

        conflicted_file_total = d.pop("ConflictedFileTotal")

        object_count = d.pop("ObjectCount")

        resolution = BlackBoxResolutionEnum(d.pop("Resolution"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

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

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host = _parse_host(d.pop("Host", UNSET))

        def _parse_source_file(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_file = _parse_source_file(d.pop("SourceFile", UNSET))

        def _parse_source_line(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        source_line = _parse_source_line(d.pop("SourceLine", UNSET))

        def _parse_method(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        method = _parse_method(d.pop("Method", UNSET))

        def _parse_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = MissionFailureKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_mechanism(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mechanism = _parse_mechanism(d.pop("Mechanism", UNSET))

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

        def _parse_triage_confidence(data: object) -> BlackBoxConfidenceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                triage_confidence_type_0 = BlackBoxConfidenceEnum(data)

                return triage_confidence_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxConfidenceEnum | None | Unset, data)

        triage_confidence = _parse_triage_confidence(d.pop("TriageConfidence", UNSET))

        def _parse_self_healing_proposal(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        self_healing_proposal = _parse_self_healing_proposal(d.pop("SelfHealingProposal", UNSET))

        def _parse_detection_gap(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detection_gap = _parse_detection_gap(d.pop("DetectionGap", UNSET))

        def _parse_top_proposed_change(data: object) -> BlackBoxProposedChange | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                top_proposed_change_type_0 = BlackBoxProposedChange.from_dict(data)

                return top_proposed_change_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxProposedChange | None | Unset, data)

        top_proposed_change = _parse_top_proposed_change(d.pop("TopProposedChange", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        black_box_digest = cls(
            entry_id=entry_id,
            subject_type=subject_type,
            attempt=attempt,
            capture_mode=capture_mode,
            state=state,
            phase=phase,
            step=step,
            triage=triage,
            triage_suspected=triage_suspected,
            resilience_in_scope=resilience_in_scope,
            self_healable=self_healable,
            resilience_severity=resilience_severity,
            why=why,
            recovery_paths=recovery_paths,
            conflicted_file_total=conflicted_file_total,
            object_count=object_count,
            resolution=resolution,
            created_utc=created_utc,
            mission_id=mission_id,
            voyage_id=voyage_id,
            title=title,
            vessel_name=vessel_name,
            host=host,
            source_file=source_file,
            source_line=source_line,
            method=method,
            kind=kind,
            reason=reason,
            mechanism=mechanism,
            status_before=status_before,
            status_after=status_after,
            triage_confidence=triage_confidence,
            self_healing_proposal=self_healing_proposal,
            detection_gap=detection_gap,
            top_proposed_change=top_proposed_change,
            summary=summary,
        )

        black_box_digest.additional_properties = d
        return black_box_digest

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
