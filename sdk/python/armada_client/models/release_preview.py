from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.release_approval_line import ReleaseApprovalLine
    from ..models.release_command_preview import ReleaseCommandPreview
    from ..models.release_condition_result import ReleaseConditionResult
    from ..models.release_dependent import ReleaseDependent
    from ..models.release_proposal import ReleaseProposal
    from ..models.release_secret_preview import ReleaseSecretPreview


T = TypeVar("T", bound="ReleasePreview")

_WIRE_NAMES = camel_names(
    "VesselId",
    "FirstRelease",
    "PermanenceNote",
    "Containment",
    "Ready",
    "Commands",
    "Packages",
    "Files",
    "Secrets",
    "Conditions",
    "Dependents",
    "ReleaseId",
    "HarborId",
    "EmployeeId",
    "VerifierEmployeeId",
    "TagName",
    "Proposal",
)


@_attrs_define
class ReleasePreview:
    """
    Attributes:
        vessel_id (str):
        first_release (bool):
        permanence_note (str):
        containment (str):
        ready (bool):
        commands (list[ReleaseCommandPreview]):
        packages (list[ReleaseApprovalLine]):
        files (list[ReleaseApprovalLine]):
        secrets (list[ReleaseSecretPreview]):
        conditions (list[ReleaseConditionResult]):
        dependents (list[ReleaseDependent]):
        release_id (None | str | Unset):
        harbor_id (None | str | Unset):
        employee_id (None | str | Unset):
        verifier_employee_id (None | str | Unset):
        tag_name (None | str | Unset):
        proposal (None | ReleaseProposal | Unset):
    """

    vessel_id: str
    first_release: bool
    permanence_note: str
    containment: str
    ready: bool
    commands: list[ReleaseCommandPreview]
    packages: list[ReleaseApprovalLine]
    files: list[ReleaseApprovalLine]
    secrets: list[ReleaseSecretPreview]
    conditions: list[ReleaseConditionResult]
    dependents: list[ReleaseDependent]
    release_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    verifier_employee_id: None | str | Unset = UNSET
    tag_name: None | str | Unset = UNSET
    proposal: None | ReleaseProposal | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.release_proposal import ReleaseProposal  # noqa: PLC0415

        vessel_id = self.vessel_id

        first_release = self.first_release

        permanence_note = self.permanence_note

        containment = self.containment

        ready = self.ready

        commands = []
        for commands_item_data in self.commands:
            commands_item = commands_item_data.to_dict()
            commands.append(commands_item)

        packages = []
        for packages_item_data in self.packages:
            packages_item = packages_item_data.to_dict()
            packages.append(packages_item)

        files = []
        for files_item_data in self.files:
            files_item = files_item_data.to_dict()
            files.append(files_item)

        secrets = []
        for secrets_item_data in self.secrets:
            secrets_item = secrets_item_data.to_dict()
            secrets.append(secrets_item)

        conditions = []
        for conditions_item_data in self.conditions:
            conditions_item = conditions_item_data.to_dict()
            conditions.append(conditions_item)

        dependents = []
        for dependents_item_data in self.dependents:
            dependents_item = dependents_item_data.to_dict()
            dependents.append(dependents_item)

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        verifier_employee_id: None | str | Unset
        if isinstance(self.verifier_employee_id, Unset):
            verifier_employee_id = UNSET
        else:
            verifier_employee_id = self.verifier_employee_id

        tag_name: None | str | Unset
        if isinstance(self.tag_name, Unset):
            tag_name = UNSET
        else:
            tag_name = self.tag_name

        proposal: dict[str, Any] | None | Unset
        if isinstance(self.proposal, Unset):
            proposal = UNSET
        elif isinstance(self.proposal, ReleaseProposal):
            proposal = self.proposal.to_dict()
        else:
            proposal = self.proposal

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "FirstRelease": first_release,
                "PermanenceNote": permanence_note,
                "Containment": containment,
                "Ready": ready,
                "Commands": commands,
                "Packages": packages,
                "Files": files,
                "Secrets": secrets,
                "Conditions": conditions,
                "Dependents": dependents,
            }
        )
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if verifier_employee_id is not UNSET:
            field_dict["VerifierEmployeeId"] = verifier_employee_id
        if tag_name is not UNSET:
            field_dict["TagName"] = tag_name
        if proposal is not UNSET:
            field_dict["Proposal"] = proposal

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_approval_line import ReleaseApprovalLine  # noqa: PLC0415
        from ..models.release_command_preview import ReleaseCommandPreview  # noqa: PLC0415
        from ..models.release_condition_result import ReleaseConditionResult  # noqa: PLC0415
        from ..models.release_dependent import ReleaseDependent  # noqa: PLC0415
        from ..models.release_proposal import ReleaseProposal  # noqa: PLC0415
        from ..models.release_secret_preview import ReleaseSecretPreview  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        first_release = d.pop("FirstRelease")

        permanence_note = d.pop("PermanenceNote")

        containment = d.pop("Containment")

        ready = d.pop("Ready")

        commands = []
        _commands = d.pop("Commands")
        for commands_item_data in _commands:
            commands_item = ReleaseCommandPreview.from_dict(commands_item_data)

            commands.append(commands_item)

        packages = []
        _packages = d.pop("Packages")
        for packages_item_data in _packages:
            packages_item = ReleaseApprovalLine.from_dict(packages_item_data)

            packages.append(packages_item)

        files = []
        _files = d.pop("Files")
        for files_item_data in _files:
            files_item = ReleaseApprovalLine.from_dict(files_item_data)

            files.append(files_item)

        secrets = []
        _secrets = d.pop("Secrets")
        for secrets_item_data in _secrets:
            secrets_item = ReleaseSecretPreview.from_dict(secrets_item_data)

            secrets.append(secrets_item)

        conditions = []
        _conditions = d.pop("Conditions")
        for conditions_item_data in _conditions:
            conditions_item = ReleaseConditionResult.from_dict(conditions_item_data)

            conditions.append(conditions_item)

        dependents = []
        _dependents = d.pop("Dependents")
        for dependents_item_data in _dependents:
            dependents_item = ReleaseDependent.from_dict(dependents_item_data)

            dependents.append(dependents_item)

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_verifier_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verifier_employee_id = _parse_verifier_employee_id(d.pop("VerifierEmployeeId", UNSET))

        def _parse_tag_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tag_name = _parse_tag_name(d.pop("TagName", UNSET))

        def _parse_proposal(data: object) -> None | ReleaseProposal | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                proposal_type_0 = ReleaseProposal.from_dict(data)

                return proposal_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ReleaseProposal | Unset, data)

        proposal = _parse_proposal(d.pop("Proposal", UNSET))

        release_preview = cls(
            vessel_id=vessel_id,
            first_release=first_release,
            permanence_note=permanence_note,
            containment=containment,
            ready=ready,
            commands=commands,
            packages=packages,
            files=files,
            secrets=secrets,
            conditions=conditions,
            dependents=dependents,
            release_id=release_id,
            harbor_id=harbor_id,
            employee_id=employee_id,
            verifier_employee_id=verifier_employee_id,
            tag_name=tag_name,
            proposal=proposal,
        )

        release_preview.additional_properties = d
        return release_preview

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
