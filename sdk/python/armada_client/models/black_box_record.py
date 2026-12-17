from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..models.black_box_state_enum import BlackBoxStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_analysis import BlackBoxAnalysis
    from ..models.black_box_attempt import BlackBoxAttempt
    from ..models.black_box_classification import BlackBoxClassification
    from ..models.black_box_configuration import BlackBoxConfiguration
    from ..models.black_box_conflict import BlackBoxConflict
    from ..models.black_box_evidence_index import BlackBoxEvidenceIndex
    from ..models.black_box_handoff_trail import BlackBoxHandoffTrail
    from ..models.black_box_mechanism import BlackBoxMechanism
    from ..models.black_box_redaction import BlackBoxRedaction
    from ..models.black_box_related import BlackBoxRelated
    from ..models.black_box_scope import BlackBoxScope
    from ..models.black_box_site import BlackBoxSite
    from ..models.black_box_status_change import BlackBoxStatusChange
    from ..models.black_box_subject import BlackBoxSubject
    from ..models.black_box_truncation import BlackBoxTruncation
    from ..models.black_box_voyage_rollup import BlackBoxVoyageRollup
    from ..models.black_box_workspace import BlackBoxWorkspace


T = TypeVar("T", bound="BlackBoxRecord")

_WIRE_NAMES = camel_names(
    "EntryId",
    "SchemaVersion",
    "RulesVersion",
    "CaptureMode",
    "State",
    "CreatedUtc",
    "Attempts",
    "Redaction",
    "Truncation",
    "Subject",
    "Status",
    "Site",
    "Mechanism",
    "Classification",
    "Workspace",
    "Conflict",
    "Scope",
    "Configuration",
    "Evidence",
    "Analysis",
    "Related",
    "Voyage",
    "Handoff",
)


@_attrs_define
class BlackBoxRecord:
    """
    Attributes:
        entry_id (str):
        schema_version (int):
        rules_version (int):
        capture_mode (BlackBoxCaptureModeEnum):
        state (BlackBoxStateEnum):
        created_utc (datetime.datetime):
        attempts (list[BlackBoxAttempt]):
        redaction (BlackBoxRedaction):
        truncation (BlackBoxTruncation):
        subject (BlackBoxSubject | None | Unset):
        status (BlackBoxStatusChange | None | Unset):
        site (BlackBoxSite | None | Unset):
        mechanism (BlackBoxMechanism | None | Unset):
        classification (BlackBoxClassification | None | Unset):
        workspace (BlackBoxWorkspace | None | Unset):
        conflict (BlackBoxConflict | None | Unset):
        scope (BlackBoxScope | None | Unset):
        configuration (BlackBoxConfiguration | None | Unset):
        evidence (BlackBoxEvidenceIndex | None | Unset):
        analysis (BlackBoxAnalysis | None | Unset):
        related (BlackBoxRelated | None | Unset):
        voyage (BlackBoxVoyageRollup | None | Unset):
        handoff (BlackBoxHandoffTrail | None | Unset):
    """

    entry_id: str
    schema_version: int
    rules_version: int
    capture_mode: BlackBoxCaptureModeEnum
    state: BlackBoxStateEnum
    created_utc: datetime.datetime
    attempts: list[BlackBoxAttempt]
    redaction: BlackBoxRedaction
    truncation: BlackBoxTruncation
    subject: BlackBoxSubject | None | Unset = UNSET
    status: BlackBoxStatusChange | None | Unset = UNSET
    site: BlackBoxSite | None | Unset = UNSET
    mechanism: BlackBoxMechanism | None | Unset = UNSET
    classification: BlackBoxClassification | None | Unset = UNSET
    workspace: BlackBoxWorkspace | None | Unset = UNSET
    conflict: BlackBoxConflict | None | Unset = UNSET
    scope: BlackBoxScope | None | Unset = UNSET
    configuration: BlackBoxConfiguration | None | Unset = UNSET
    evidence: BlackBoxEvidenceIndex | None | Unset = UNSET
    analysis: BlackBoxAnalysis | None | Unset = UNSET
    related: BlackBoxRelated | None | Unset = UNSET
    voyage: BlackBoxVoyageRollup | None | Unset = UNSET
    handoff: BlackBoxHandoffTrail | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_analysis import BlackBoxAnalysis  # noqa: PLC0415
        from ..models.black_box_classification import BlackBoxClassification  # noqa: PLC0415
        from ..models.black_box_configuration import BlackBoxConfiguration  # noqa: PLC0415
        from ..models.black_box_conflict import BlackBoxConflict  # noqa: PLC0415
        from ..models.black_box_evidence_index import BlackBoxEvidenceIndex  # noqa: PLC0415
        from ..models.black_box_handoff_trail import BlackBoxHandoffTrail  # noqa: PLC0415
        from ..models.black_box_mechanism import BlackBoxMechanism  # noqa: PLC0415
        from ..models.black_box_related import BlackBoxRelated  # noqa: PLC0415
        from ..models.black_box_scope import BlackBoxScope  # noqa: PLC0415
        from ..models.black_box_site import BlackBoxSite  # noqa: PLC0415
        from ..models.black_box_status_change import BlackBoxStatusChange  # noqa: PLC0415
        from ..models.black_box_subject import BlackBoxSubject  # noqa: PLC0415
        from ..models.black_box_voyage_rollup import BlackBoxVoyageRollup  # noqa: PLC0415
        from ..models.black_box_workspace import BlackBoxWorkspace  # noqa: PLC0415

        entry_id = self.entry_id

        schema_version = self.schema_version

        rules_version = self.rules_version

        capture_mode = self.capture_mode.value

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        attempts = []
        for attempts_item_data in self.attempts:
            attempts_item = attempts_item_data.to_dict()
            attempts.append(attempts_item)

        redaction = self.redaction.to_dict()

        truncation = self.truncation.to_dict()

        subject: dict[str, Any] | None | Unset
        if isinstance(self.subject, Unset):
            subject = UNSET
        elif isinstance(self.subject, BlackBoxSubject):
            subject = self.subject.to_dict()
        else:
            subject = self.subject

        status: dict[str, Any] | None | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, BlackBoxStatusChange):
            status = self.status.to_dict()
        else:
            status = self.status

        site: dict[str, Any] | None | Unset
        if isinstance(self.site, Unset):
            site = UNSET
        elif isinstance(self.site, BlackBoxSite):
            site = self.site.to_dict()
        else:
            site = self.site

        mechanism: dict[str, Any] | None | Unset
        if isinstance(self.mechanism, Unset):
            mechanism = UNSET
        elif isinstance(self.mechanism, BlackBoxMechanism):
            mechanism = self.mechanism.to_dict()
        else:
            mechanism = self.mechanism

        classification: dict[str, Any] | None | Unset
        if isinstance(self.classification, Unset):
            classification = UNSET
        elif isinstance(self.classification, BlackBoxClassification):
            classification = self.classification.to_dict()
        else:
            classification = self.classification

        workspace: dict[str, Any] | None | Unset
        if isinstance(self.workspace, Unset):
            workspace = UNSET
        elif isinstance(self.workspace, BlackBoxWorkspace):
            workspace = self.workspace.to_dict()
        else:
            workspace = self.workspace

        conflict: dict[str, Any] | None | Unset
        if isinstance(self.conflict, Unset):
            conflict = UNSET
        elif isinstance(self.conflict, BlackBoxConflict):
            conflict = self.conflict.to_dict()
        else:
            conflict = self.conflict

        scope: dict[str, Any] | None | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        elif isinstance(self.scope, BlackBoxScope):
            scope = self.scope.to_dict()
        else:
            scope = self.scope

        configuration: dict[str, Any] | None | Unset
        if isinstance(self.configuration, Unset):
            configuration = UNSET
        elif isinstance(self.configuration, BlackBoxConfiguration):
            configuration = self.configuration.to_dict()
        else:
            configuration = self.configuration

        evidence: dict[str, Any] | None | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        elif isinstance(self.evidence, BlackBoxEvidenceIndex):
            evidence = self.evidence.to_dict()
        else:
            evidence = self.evidence

        analysis: dict[str, Any] | None | Unset
        if isinstance(self.analysis, Unset):
            analysis = UNSET
        elif isinstance(self.analysis, BlackBoxAnalysis):
            analysis = self.analysis.to_dict()
        else:
            analysis = self.analysis

        related: dict[str, Any] | None | Unset
        if isinstance(self.related, Unset):
            related = UNSET
        elif isinstance(self.related, BlackBoxRelated):
            related = self.related.to_dict()
        else:
            related = self.related

        voyage: dict[str, Any] | None | Unset
        if isinstance(self.voyage, Unset):
            voyage = UNSET
        elif isinstance(self.voyage, BlackBoxVoyageRollup):
            voyage = self.voyage.to_dict()
        else:
            voyage = self.voyage

        handoff: dict[str, Any] | None | Unset
        if isinstance(self.handoff, Unset):
            handoff = UNSET
        elif isinstance(self.handoff, BlackBoxHandoffTrail):
            handoff = self.handoff.to_dict()
        else:
            handoff = self.handoff

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "SchemaVersion": schema_version,
                "RulesVersion": rules_version,
                "CaptureMode": capture_mode,
                "State": state,
                "CreatedUtc": created_utc,
                "Attempts": attempts,
                "Redaction": redaction,
                "Truncation": truncation,
            }
        )
        if subject is not UNSET:
            field_dict["Subject"] = subject
        if status is not UNSET:
            field_dict["Status"] = status
        if site is not UNSET:
            field_dict["Site"] = site
        if mechanism is not UNSET:
            field_dict["Mechanism"] = mechanism
        if classification is not UNSET:
            field_dict["Classification"] = classification
        if workspace is not UNSET:
            field_dict["Workspace"] = workspace
        if conflict is not UNSET:
            field_dict["Conflict"] = conflict
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if configuration is not UNSET:
            field_dict["Configuration"] = configuration
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence
        if analysis is not UNSET:
            field_dict["Analysis"] = analysis
        if related is not UNSET:
            field_dict["Related"] = related
        if voyage is not UNSET:
            field_dict["Voyage"] = voyage
        if handoff is not UNSET:
            field_dict["Handoff"] = handoff

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_analysis import BlackBoxAnalysis  # noqa: PLC0415
        from ..models.black_box_attempt import BlackBoxAttempt  # noqa: PLC0415
        from ..models.black_box_classification import BlackBoxClassification  # noqa: PLC0415
        from ..models.black_box_configuration import BlackBoxConfiguration  # noqa: PLC0415
        from ..models.black_box_conflict import BlackBoxConflict  # noqa: PLC0415
        from ..models.black_box_evidence_index import BlackBoxEvidenceIndex  # noqa: PLC0415
        from ..models.black_box_handoff_trail import BlackBoxHandoffTrail  # noqa: PLC0415
        from ..models.black_box_mechanism import BlackBoxMechanism  # noqa: PLC0415
        from ..models.black_box_redaction import BlackBoxRedaction  # noqa: PLC0415
        from ..models.black_box_related import BlackBoxRelated  # noqa: PLC0415
        from ..models.black_box_scope import BlackBoxScope  # noqa: PLC0415
        from ..models.black_box_site import BlackBoxSite  # noqa: PLC0415
        from ..models.black_box_status_change import BlackBoxStatusChange  # noqa: PLC0415
        from ..models.black_box_subject import BlackBoxSubject  # noqa: PLC0415
        from ..models.black_box_truncation import BlackBoxTruncation  # noqa: PLC0415
        from ..models.black_box_voyage_rollup import BlackBoxVoyageRollup  # noqa: PLC0415
        from ..models.black_box_workspace import BlackBoxWorkspace  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        schema_version = d.pop("SchemaVersion")

        rules_version = d.pop("RulesVersion")

        capture_mode = BlackBoxCaptureModeEnum(d.pop("CaptureMode"))

        state = BlackBoxStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        attempts = []
        _attempts = d.pop("Attempts")
        for attempts_item_data in _attempts:
            attempts_item = BlackBoxAttempt.from_dict(attempts_item_data)

            attempts.append(attempts_item)

        redaction = BlackBoxRedaction.from_dict(d.pop("Redaction"))

        truncation = BlackBoxTruncation.from_dict(d.pop("Truncation"))

        def _parse_subject(data: object) -> BlackBoxSubject | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                subject_type_0 = BlackBoxSubject.from_dict(data)

                return subject_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxSubject | None | Unset, data)

        subject = _parse_subject(d.pop("Subject", UNSET))

        def _parse_status(data: object) -> BlackBoxStatusChange | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                status_type_0 = BlackBoxStatusChange.from_dict(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStatusChange | None | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_site(data: object) -> BlackBoxSite | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                site_type_0 = BlackBoxSite.from_dict(data)

                return site_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxSite | None | Unset, data)

        site = _parse_site(d.pop("Site", UNSET))

        def _parse_mechanism(data: object) -> BlackBoxMechanism | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                mechanism_type_0 = BlackBoxMechanism.from_dict(data)

                return mechanism_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxMechanism | None | Unset, data)

        mechanism = _parse_mechanism(d.pop("Mechanism", UNSET))

        def _parse_classification(data: object) -> BlackBoxClassification | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                classification_type_0 = BlackBoxClassification.from_dict(data)

                return classification_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxClassification | None | Unset, data)

        classification = _parse_classification(d.pop("Classification", UNSET))

        def _parse_workspace(data: object) -> BlackBoxWorkspace | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                workspace_type_0 = BlackBoxWorkspace.from_dict(data)

                return workspace_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxWorkspace | None | Unset, data)

        workspace = _parse_workspace(d.pop("Workspace", UNSET))

        def _parse_conflict(data: object) -> BlackBoxConflict | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                conflict_type_0 = BlackBoxConflict.from_dict(data)

                return conflict_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxConflict | None | Unset, data)

        conflict = _parse_conflict(d.pop("Conflict", UNSET))

        def _parse_scope(data: object) -> BlackBoxScope | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                scope_type_0 = BlackBoxScope.from_dict(data)

                return scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxScope | None | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_configuration(data: object) -> BlackBoxConfiguration | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                configuration_type_0 = BlackBoxConfiguration.from_dict(data)

                return configuration_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxConfiguration | None | Unset, data)

        configuration = _parse_configuration(d.pop("Configuration", UNSET))

        def _parse_evidence(data: object) -> BlackBoxEvidenceIndex | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                evidence_type_0 = BlackBoxEvidenceIndex.from_dict(data)

                return evidence_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxEvidenceIndex | None | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        def _parse_analysis(data: object) -> BlackBoxAnalysis | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                analysis_type_0 = BlackBoxAnalysis.from_dict(data)

                return analysis_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxAnalysis | None | Unset, data)

        analysis = _parse_analysis(d.pop("Analysis", UNSET))

        def _parse_related(data: object) -> BlackBoxRelated | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                related_type_0 = BlackBoxRelated.from_dict(data)

                return related_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxRelated | None | Unset, data)

        related = _parse_related(d.pop("Related", UNSET))

        def _parse_voyage(data: object) -> BlackBoxVoyageRollup | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                voyage_type_0 = BlackBoxVoyageRollup.from_dict(data)

                return voyage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxVoyageRollup | None | Unset, data)

        voyage = _parse_voyage(d.pop("Voyage", UNSET))

        def _parse_handoff(data: object) -> BlackBoxHandoffTrail | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                handoff_type_0 = BlackBoxHandoffTrail.from_dict(data)

                return handoff_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxHandoffTrail | None | Unset, data)

        handoff = _parse_handoff(d.pop("Handoff", UNSET))

        black_box_record = cls(
            entry_id=entry_id,
            schema_version=schema_version,
            rules_version=rules_version,
            capture_mode=capture_mode,
            state=state,
            created_utc=created_utc,
            attempts=attempts,
            redaction=redaction,
            truncation=truncation,
            subject=subject,
            status=status,
            site=site,
            mechanism=mechanism,
            classification=classification,
            workspace=workspace,
            conflict=conflict,
            scope=scope,
            configuration=configuration,
            evidence=evidence,
            analysis=analysis,
            related=related,
            voyage=voyage,
            handoff=handoff,
        )

        black_box_record.additional_properties = d
        return black_box_record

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
