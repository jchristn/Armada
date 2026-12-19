from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_revision_origin_enum import EmployeeRevisionOriginEnum
from ..models.retune_class_enum import RetuneClassEnum
from ..models.retune_effect_enum import RetuneEffectEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.definition_change import DefinitionChange
    from ..models.insight_value import InsightValue
    from ..models.organization_refusal import OrganizationRefusal
    from ..models.retune_evidence_check import RetuneEvidenceCheck


T = TypeVar("T", bound="RetunePreview")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Classes",
    "Changes",
    "Origin",
    "Evidence",
    "Performance",
    "LockedFields",
    "Effect",
    "Allowed",
    "NeedsApproval",
    "Refusals",
    "Explanation",
    "MatchesRevision",
    "ProjectProfileId",
)


@_attrs_define
class RetunePreview:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        classes (list[RetuneClassEnum]):
        changes (list[DefinitionChange]):
        origin (EmployeeRevisionOriginEnum):
        evidence (list[RetuneEvidenceCheck]):
        performance (list[InsightValue]):
        locked_fields (list[str]):
        effect (RetuneEffectEnum):
        allowed (bool):
        needs_approval (bool):
        refusals (list[OrganizationRefusal]):
        explanation (str):
        matches_revision (int | None | Unset):
        project_profile_id (None | str | Unset):
    """

    employee_id: str
    employee_name: str
    classes: list[RetuneClassEnum]
    changes: list[DefinitionChange]
    origin: EmployeeRevisionOriginEnum
    evidence: list[RetuneEvidenceCheck]
    performance: list[InsightValue]
    locked_fields: list[str]
    effect: RetuneEffectEnum
    allowed: bool
    needs_approval: bool
    refusals: list[OrganizationRefusal]
    explanation: str
    matches_revision: int | None | Unset = UNSET
    project_profile_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        classes = []
        for classes_item_data in self.classes:
            classes_item = classes_item_data.value
            classes.append(classes_item)

        changes = []
        for changes_item_data in self.changes:
            changes_item = changes_item_data.to_dict()
            changes.append(changes_item)

        origin = self.origin.value

        evidence = []
        for evidence_item_data in self.evidence:
            evidence_item = evidence_item_data.to_dict()
            evidence.append(evidence_item)

        performance = []
        for performance_item_data in self.performance:
            performance_item = performance_item_data.to_dict()
            performance.append(performance_item)

        locked_fields = self.locked_fields

        effect = self.effect.value

        allowed = self.allowed

        needs_approval = self.needs_approval

        refusals = []
        for refusals_item_data in self.refusals:
            refusals_item = refusals_item_data.to_dict()
            refusals.append(refusals_item)

        explanation = self.explanation

        matches_revision: int | None | Unset
        if isinstance(self.matches_revision, Unset):
            matches_revision = UNSET
        else:
            matches_revision = self.matches_revision

        project_profile_id: None | str | Unset
        if isinstance(self.project_profile_id, Unset):
            project_profile_id = UNSET
        else:
            project_profile_id = self.project_profile_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Classes": classes,
                "Changes": changes,
                "Origin": origin,
                "Evidence": evidence,
                "Performance": performance,
                "LockedFields": locked_fields,
                "Effect": effect,
                "Allowed": allowed,
                "NeedsApproval": needs_approval,
                "Refusals": refusals,
                "Explanation": explanation,
            }
        )
        if matches_revision is not UNSET:
            field_dict["MatchesRevision"] = matches_revision
        if project_profile_id is not UNSET:
            field_dict["ProjectProfileId"] = project_profile_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.definition_change import DefinitionChange  # noqa: PLC0415
        from ..models.insight_value import InsightValue  # noqa: PLC0415
        from ..models.organization_refusal import OrganizationRefusal  # noqa: PLC0415
        from ..models.retune_evidence_check import RetuneEvidenceCheck  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        classes = []
        _classes = d.pop("Classes")
        for classes_item_data in _classes:
            classes_item = RetuneClassEnum(classes_item_data)

            classes.append(classes_item)

        changes = []
        _changes = d.pop("Changes")
        for changes_item_data in _changes:
            changes_item = DefinitionChange.from_dict(changes_item_data)

            changes.append(changes_item)

        origin = EmployeeRevisionOriginEnum(d.pop("Origin"))

        evidence = []
        _evidence = d.pop("Evidence")
        for evidence_item_data in _evidence:
            evidence_item = RetuneEvidenceCheck.from_dict(evidence_item_data)

            evidence.append(evidence_item)

        performance = []
        _performance = d.pop("Performance")
        for performance_item_data in _performance:
            performance_item = InsightValue.from_dict(performance_item_data)

            performance.append(performance_item)

        locked_fields = cast(list[str], d.pop("LockedFields"))

        effect = RetuneEffectEnum(d.pop("Effect"))

        allowed = d.pop("Allowed")

        needs_approval = d.pop("NeedsApproval")

        refusals = []
        _refusals = d.pop("Refusals")
        for refusals_item_data in _refusals:
            refusals_item = OrganizationRefusal.from_dict(refusals_item_data)

            refusals.append(refusals_item)

        explanation = d.pop("Explanation")

        def _parse_matches_revision(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        matches_revision = _parse_matches_revision(d.pop("MatchesRevision", UNSET))

        def _parse_project_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        project_profile_id = _parse_project_profile_id(d.pop("ProjectProfileId", UNSET))

        retune_preview = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            classes=classes,
            changes=changes,
            origin=origin,
            evidence=evidence,
            performance=performance,
            locked_fields=locked_fields,
            effect=effect,
            allowed=allowed,
            needs_approval=needs_approval,
            refusals=refusals,
            explanation=explanation,
            matches_revision=matches_revision,
            project_profile_id=project_profile_id,
        )

        retune_preview.additional_properties = d
        return retune_preview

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
