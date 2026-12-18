from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee import Employee
    from ..models.employee_revision import EmployeeRevision
    from ..models.project_profile import ProjectProfile
    from ..models.retune_preview import RetunePreview
    from ..models.retune_trial import RetuneTrial


T = TypeVar("T", bound="RetuneResult")

_WIRE_NAMES = camel_names(
    "Preview",
    "Employee",
    "Revision",
    "Trial",
    "ProjectProfile",
    "ProposalId",
)


@_attrs_define
class RetuneResult:
    """
    Attributes:
        preview (RetunePreview):
        employee (Employee | None | Unset):
        revision (EmployeeRevision | None | Unset):
        trial (None | RetuneTrial | Unset):
        project_profile (None | ProjectProfile | Unset):
        proposal_id (None | str | Unset):
    """

    preview: RetunePreview
    employee: Employee | None | Unset = UNSET
    revision: EmployeeRevision | None | Unset = UNSET
    trial: None | RetuneTrial | Unset = UNSET
    project_profile: None | ProjectProfile | Unset = UNSET
    proposal_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.employee_revision import EmployeeRevision  # noqa: PLC0415
        from ..models.project_profile import ProjectProfile  # noqa: PLC0415
        from ..models.retune_trial import RetuneTrial  # noqa: PLC0415

        preview = self.preview.to_dict()

        employee: dict[str, Any] | None | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        elif isinstance(self.employee, Employee):
            employee = self.employee.to_dict()
        else:
            employee = self.employee

        revision: dict[str, Any] | None | Unset
        if isinstance(self.revision, Unset):
            revision = UNSET
        elif isinstance(self.revision, EmployeeRevision):
            revision = self.revision.to_dict()
        else:
            revision = self.revision

        trial: dict[str, Any] | None | Unset
        if isinstance(self.trial, Unset):
            trial = UNSET
        elif isinstance(self.trial, RetuneTrial):
            trial = self.trial.to_dict()
        else:
            trial = self.trial

        project_profile: dict[str, Any] | None | Unset
        if isinstance(self.project_profile, Unset):
            project_profile = UNSET
        elif isinstance(self.project_profile, ProjectProfile):
            project_profile = self.project_profile.to_dict()
        else:
            project_profile = self.project_profile

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Preview": preview,
            }
        )
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if revision is not UNSET:
            field_dict["Revision"] = revision
        if trial is not UNSET:
            field_dict["Trial"] = trial
        if project_profile is not UNSET:
            field_dict["ProjectProfile"] = project_profile
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.employee_revision import EmployeeRevision  # noqa: PLC0415
        from ..models.project_profile import ProjectProfile  # noqa: PLC0415
        from ..models.retune_preview import RetunePreview  # noqa: PLC0415
        from ..models.retune_trial import RetuneTrial  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        preview = RetunePreview.from_dict(d.pop("Preview"))

        def _parse_employee(data: object) -> Employee | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                employee_type_0 = Employee.from_dict(data)

                return employee_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Employee | None | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_revision(data: object) -> EmployeeRevision | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                revision_type_0 = EmployeeRevision.from_dict(data)

                return revision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeeRevision | None | Unset, data)

        revision = _parse_revision(d.pop("Revision", UNSET))

        def _parse_trial(data: object) -> None | RetuneTrial | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                trial_type_0 = RetuneTrial.from_dict(data)

                return trial_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetuneTrial | Unset, data)

        trial = _parse_trial(d.pop("Trial", UNSET))

        def _parse_project_profile(data: object) -> None | ProjectProfile | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                project_profile_type_0 = ProjectProfile.from_dict(data)

                return project_profile_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ProjectProfile | Unset, data)

        project_profile = _parse_project_profile(d.pop("ProjectProfile", UNSET))

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        retune_result = cls(
            preview=preview,
            employee=employee,
            revision=revision,
            trial=trial,
            project_profile=project_profile,
            proposal_id=proposal_id,
        )

        retune_result.additional_properties = d
        return retune_result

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
